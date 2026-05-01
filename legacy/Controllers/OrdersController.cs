// LEGACY: This is intentionally bad code — it represents what real
// "enterprise" .NET Framework 4.x APIs look like in production.
// See ../modern/ for the modernized version.

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using LegacyOrderApi.Models;
using LegacyOrderApi.Services;

namespace LegacyOrderApi.Controllers
{
    [RoutePrefix("api/orders")]
    public class OrdersController : ApiController
    {
        // Problems:
        // 1. Connection string read via ConfigurationManager (web.config coupling)
        // 2. No async — every DB call blocks an ASP.NET worker thread
        // 3. Validation, business logic, persistence, emailing all in one method
        // 4. Static services impossible to mock → impossible to unit test
        // 5. Manual SQL with string concatenation hazards in older code
        // 6. Logger calls scattered ad-hoc; no structured logging

        [HttpPost, Route("")]
        public IHttpActionResult Create(OrderDto dto)
        {
            // Inline validation
            if (dto == null) return BadRequest("Body required");
            if (string.IsNullOrWhiteSpace(dto.CustomerEmail))
                return BadRequest("Email required");
            if (dto.Items == null || dto.Items.Count == 0)
                return BadRequest("Order must have items");

            int orderId;
            try
            {
                using (var conn = new SqlConnection(
                    ConfigurationManager.ConnectionStrings["Db"].ConnectionString))
                {
                    conn.Open();
                    var tx = conn.BeginTransaction();
                    try
                    {
                        var cmd = new SqlCommand(
                            "INSERT INTO Orders (CustomerEmail, CreatedAt) " +
                            "OUTPUT INSERTED.Id VALUES (@e, GETUTCDATE())",
                            conn, tx);
                        cmd.Parameters.AddWithValue("@e", dto.CustomerEmail);
                        orderId = (int)cmd.ExecuteScalar();

                        foreach (var item in dto.Items)
                        {
                            var itemCmd = new SqlCommand(
                                "INSERT INTO OrderItems (OrderId, Sku, Quantity, UnitPrice) " +
                                "VALUES (@oid, @sku, @qty, @price)", conn, tx);
                            itemCmd.Parameters.AddWithValue("@oid", orderId);
                            itemCmd.Parameters.AddWithValue("@sku", item.Sku);
                            itemCmd.Parameters.AddWithValue("@qty", item.Quantity);
                            itemCmd.Parameters.AddWithValue("@price", item.UnitPrice);
                            itemCmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }

                // Synchronous email — blocks the request thread for hundreds of ms.
                // If SMTP is slow, throughput collapses.
                EmailService.SendConfirmation(dto.CustomerEmail, orderId);

                Logger.Log("Order created: " + orderId);
            }
            catch (Exception ex)
            {
                Logger.Log("Order creation failed: " + ex);
                return InternalServerError(ex);
            }

            return Created(new Uri(Request.RequestUri, orderId.ToString()),
                           new { id = orderId });
        }

        [HttpGet, Route("{id:int}")]
        public IHttpActionResult Get(int id)
        {
            using (var conn = new SqlConnection(
                ConfigurationManager.ConnectionStrings["Db"].ConnectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(
                    "SELECT Id, CustomerEmail, CreatedAt FROM Orders WHERE Id = @id", conn);
                cmd.Parameters.AddWithValue("@id", id);

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return NotFound();

                    var order = new OrderDto
                    {
                        Id = reader.GetInt32(0),
                        CustomerEmail = reader.GetString(1),
                        CreatedAt = reader.GetDateTime(2),
                        Items = new List<OrderItemDto>()
                    };

                    return Ok(order);
                }
            }
        }
    }
}
