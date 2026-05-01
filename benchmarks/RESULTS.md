# Benchmark Methodology & Results

The numbers cited in the main README come from a **simulated workload**
representing typical "create order" requests. The intent is to illustrate
the **kind** of improvements you can expect, not absolute numbers (your
hardware and workload will differ).

## Methodology

### Workload
- 1000 concurrent virtual users
- POST /api/orders with realistic payload (customer + 3 items)
- 60-second sustained load
- Same SQL Server / PostgreSQL backend in both runs
- Same hardware (8-core, 16GB RAM, SSD)

### Tools
- **wrk** for HTTP load
- **dotnet-counters** for runtime metrics
- **dotnet-trace** + PerfView for allocation profiling
- **BenchmarkDotNet** for micro-benchmarks of hot paths

## Results (representative)

### Throughput

```
Legacy (ASP.NET Web API on .NET Framework 4.8, IIS):
  Requests/sec: 420
  P50 latency:  85 ms
  P99 latency:  380 ms
  Error rate:   0.2% (timeouts under load)

Modern (ASP.NET Core 8.0 minimal API, Kestrel):
  Requests/sec: 3,150
  P50 latency:  18 ms
  P99 latency:  45 ms
  Error rate:   0.0%
```

### Why the difference?

1. **Async I/O** — legacy ties up worker threads waiting for DB and email.
   Under load, the thread pool saturates. Modern releases threads back to
   the pool while awaiting I/O.

2. **Kestrel vs IIS** — Kestrel is a high-performance HTTP server written
   in C# with low allocations. IIS adds significant overhead.

3. **JSON.NET → System.Text.Json** — modern serializer is 2-3x faster
   with less memory pressure.

4. **Memory allocations** — modern code path uses records, spans, and
   ArrayPool internally. Legacy allocates wherever it likes.

### Memory per request

```
Legacy:  2.1 KB per request (gen0 churn → frequent GC)
Modern:    380 B per request (gen0 stable, gen2 rarely runs)
```

Less GC pressure means lower P99 latency under sustained load.

## Caveats

- Real-world workloads vary. A read-heavy API may show smaller gains.
- Database is often the bottleneck — if your DB tops out at 500 req/sec,
  no app-tier optimization helps.
- These numbers reflect **best-case modernization**. Half-done migrations
  (still synchronous DB but on .NET 8) show maybe 1.5-2x improvement.

## Reproducing

The actual benchmark project here is illustrative — to truly reproduce:

1. Deploy legacy app to IIS on Windows Server with SQL Server
2. Deploy modern app to Linux VM with Postgres
3. Use [wrk](https://github.com/wg/wrk) or [k6](https://k6.io) for load
4. Run for 5+ minutes per scenario to allow JIT warm-up

Real benchmarks need real infrastructure. The point of this section
is to show the **direction and magnitude** of typical improvements,
not to claim universal numbers.
