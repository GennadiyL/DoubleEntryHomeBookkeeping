# DEHB diagnostic logging

Version 1 design, 2026-12-15. Updated on 2027-01-01 for NLog in both local hosts. The design preserves [BRD](../requirements/BRD.md) BR-043 and NFR-005 and the file conventions in the [TRD](../requirements/TRD.md).

## Host responsibilities

Keep `ILogService` in `Shared.Contracts`. Each executable selects its implementation through DI. Version 1 needs no separate `ITelemetryService`.

| Host | Implementation | Destination | Level configuration |
| --- | --- | --- | --- |
| WinUI and local WebApi | `NLogService` | Daily local JSON Lines files | `appsettings.json` with automatic level reload |
| Master.Azure | `AzureLogService` | `ILogger` through OpenTelemetry and Azure Monitor to Application Insights | Azure App Configuration with dynamic refresh |
| Tests without a logging requirement | `NullLogService` | None | None |

`Shared.Impl` registers `NullLogService` by default. `Master.Azure` calls `AddAzureLogging()` to select the singleton `AzureLogService` from `Shared.Azure`. It forwards manual diagnostics to the worker's `ILogger` providers. The worker defaults to Warning. Roslyn instrumentation, direct OpenTelemetry export and Azure App Configuration refresh remain planned.

Use the same event conventions in all hosts. Keep diagnostic logs separate from synchronized business data and the in-memory latest synchronization report. Query Azure logs in Application Insights or the linked Log Analytics workspace (`AppTraces`). No dedicated NoSQL database is planned.

## Local host configuration

WinUI and WebApi call `AddNLogModule()` after `AddSharedModule()`. Each application owns one [NLogService](../../backend/Shared.NLog/Logging/NLogService.cs). The primary WinUI instance calls `ILogService.CleanUp()` once after the instance check and shares the logger with its business service provider across sessions. WebApi calls `CleanUp()` during local storage initialization before serving requests. WebApi keeps ASP.NET Core framework logging separate. The following settings apply to `ILogService` events.

```json
{
  "NLog": {
    "Directory": "Logs",
    "LogLevel": {
      "Default": "Warn"
    }
  }
}
```

- `NLog:Directory` accepts an absolute path or a path relative to the application base directory. An absent or blank value selects `Logs`. Restart the host after changing the directory. Use a dedicated directory because cleanup applies to all files matching the daily naming convention.
- Level changes apply without a restart. Add `"Synchronization": "Info"` under `NLog.LogLevel` to enable that category while keeping the default at `Warn`. Use `Debug`, `Info`, `Warn`, `Error`, `Fatal` or `Off`.
- The category comes from the source project under `backend`, dropping the `.Impl` suffix. When the source path lacks that directory, the logger uses the caller type inferred from the filename. The shared level flags indicate whether any configured category accepts the level. The logger checks the specific category before building the event.

## Roslyn instrumentation and levels

Start automatic Roslyn instrumentation at the business layer, including Release builds. `OnEnter`, `OnError` and `OnExit` name AOP advice used only by the transformer. During weaving, insert the advice bodies at method entry, at the end of `catch` before `throw;`, and in `finally`, respectively. Only the inserted statements, including ordinary `ILogService` calls, remain at runtime. Keep advice names out of the logging interface. Record elapsed time on exit even after a failure. Do not capture return values.

Azure Functions use manual instrumentation. Exclude these entry points from automatic instrumentation to avoid duplicate events. `MasterFunctions.Execute` and `StorageSmokeTest.Run` call `Warn("On Enter ...")` at entry, `Error("On Exit ...", exception)` for handled failures, and `Warn("On Exit ...")` in `finally`. Messages include the function name and request ID. Exit records elapsed milliseconds and the selected HTTP status with a safe outcome code. Request cancellation propagates and records a cancelled exit without an HTTP status. For downloads, the measured scope ends when the function returns the stream result.

| Event | Level | Default visibility |
| --- | --- | --- |
| Entry and exit for a method implementing any public interface member | Warn | Included |
| Entry and exit for all other methods | Info | Excluded |
| Exception caught by instrumentation | Error | Included |
| Handwritten detailed diagnostics for complex algorithms | Debug | Excluded |
| Handwritten operational warning | Warn | Included |

Resolve each method against all implemented interfaces, including inherited interfaces and explicit implementations. One matching publicly accessible interface is sufficient for Warn, even on an internal class. Methods implementing only internal interfaces, public methods with no interface mapping, and private helpers use Info. An unrelated public interface on the same class has no effect.

Keep the chosen severity when exporting. The planned Roslyn instrumentation distinguishes `MethodEnter`, `MethodExit`, `MethodException`, `Diagnostic` and `Warning` through `EventType`. The current manual Azure `Warn` calls share `EventType = Warning`. Their message prefixes identify entry and exit. No additional Trace log level is required.

At public interface boundaries, record sanitized exception details and stack traces. For intermediate calls record the method and exception type to limit duplication. Preserve the original stack on rethrow. When translating an exception, preserve the cause through `InnerException` and sanitize the entire chain before logging.

## Async methods and correlation

Await asynchronous work within the instrumented scope so that the generated catch and finally blocks observe failures and completion. Concurrent tasks may be started together and awaited with `Task.WhenAll`. A loop alone does not require sequential execution. Direct task forwarding can log exit too early and miss a later failure. Version 1 accepts this residual risk without a special rewrite.

Use W3C Trace Context for correlation across WinUI, HTTP and the isolated worker. Propagate the trace context on outbound HTTP requests and continue it on the server. Include the timestamp, severity, category, event type, declaring type, method, thread ID, trace ID and available span context. Use the trace ID for cross-host lookup. Thread IDs can change across awaits. Keep business operation identifiers separate.

## Data handling and retention

Capture only explicitly allowed, non-sensitive input parameters. Apply the level filter before formatting or serialization. Exclude credentials, tokens, authorization headers, account names, transaction amounts, bank details and raw financial payloads. Apply the same restrictions to exception messages, nested objects and manual logs.

WinUI and WebApi write one UTF-8 JSON object per line in `yyyy-MM-dd.log` in the configured directory. Use device-local dates for filenames and local timestamps with UTC offsets. Keep technical messages in English and any permitted business text in its original language. At startup, [LogFiles](../../backend/Shared.NLog/Logging/LogFiles.cs) keeps files for today and the previous six local calendar dates and removes older files. Daily rotation continues without a cleanup timer. Files that age out during the session and locked files are checked at the next startup.

The seven-day policy applies to local files. Azure retention remains a workspace or table setting. No three-day Azure retention policy was agreed.

## Runtime control and scope

Default to Warn. Allow category overrides in each host. For example, setting Synchronization to Info enables internal method diagnostics while other categories remain at Warn. Ensure downstream filters accept the selected events. Refresh worker settings on function invocations subject to the configured refresh interval. Instances may observe changes at different times. Functions host logging is configured separately.

Version 1 assumes occasional user-initiated cloud synchronization. Revisit performance and ingestion costs when measurements justify it. Consider per-user and per-database diagnostics and automatically expiring overrides for version 2. These are deferred ideas.

## Verification examples

- At Warn, an internal class implementing a public interface emits entry and exit for the mapped method. An unrelated public helper stays silent.
- At Info for Synchronization, both methods emit events in that category. Another category at Warn retains its original behavior.
- An awaited failure emits an error and an exit, preserves the exception and exposes no sensitive arguments.
- A synchronization can be followed across both hosts by trace ID. Filtering for operational warnings excludes routine method entry and exit.
