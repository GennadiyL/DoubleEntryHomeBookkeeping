# DEHB diagnostic logging

Version 1 design, 2026-12-15. Updated on 2027-01-01 for manual logging in all three entry points. The design preserves [BRD](../requirements/BRD.md) BR-043 and NFR-005 and the file conventions in the [TRD](../requirements/TRD.md).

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

## Manual logging in entry points

Instrument WinUI, WebApi and Master.Azure manually. Each host controls activation, dispatch, exception handling and completion differently. Keep these entry points outside automatic weaving until their placement rules have been defined. Use the existing `ILogService` contract unchanged. Select one boundary for each operation so that forwarding methods do not duplicate events.

| When | Call | Placement |
| --- | --- | --- |
| Entry | `log.Warn("On Enter ...")` | At the start of the selected operation, once the logger is available and any guards that skip the operation have passed. |
| Error | `log.Error("On Error ...", exception)` | In each applicable `catch`, including catches that recover or return a handled failure. Pass the original exception separately. |
| Exit | `log.Warn("On Exit ...")` | Once at the end or in `finally` when control can leave by several paths. Include elapsed milliseconds even after an error. |

Use the operation name and allowlisted technical context only. For example, a command name, synchronization trigger, host request ID, HTTP status or fixed outcome code can identify the work. Omit request paths, query values, headers, payloads, local paths, database keys, names supplied by users and raw exception text. Check the level before formatting dynamic details.

Reuse existing exception handling. Add `try`, `catch` or `finally` only where needed to observe failures and guarantee a single exit. Await the operation within the measured scope. Preserve the existing recovery, cancellation and rethrow behavior. Use `throw;` when propagating the original exception. A caught failure produces `On Enter`, `On Error`, then `On Exit`. Exit means that the scope ended, including when it failed or was cancelled.

| Host | Selected boundaries |
| --- | --- |
| WinUI | Application launch, window startup, opening the previous Local, loading Databases, database commands, Local discovery and creation attempts, automatic synchronization checks, exit synchronization and individual synchronization attempts. Record the command or trigger without the selected Local or account. |
| WebApi | `RequestLoggingMiddleware` surrounds the exception handler. It uses the registered handler name and request ID. `WebApiExceptionHandler` logs a mapped exception once. The middleware logs escaping exceptions and records the final status on exit. |
| Master.Azure | `MasterFunctions.Execute` covers the Master HTTP functions. `StorageSmokeTest.Run` covers the separate storage check. A comparison failure without an exception uses the message-only `Error` overload. Request cancellation propagates with a cancelled exit. For downloads the measured scope ends when the function returns the stream result. |

## Deferred Roslyn instrumentation and levels

Defer automatic instrumentation of the Business layer and DAL to the final implementation stage, including Release builds. `OnEnter`, `OnError` and `OnExit` name AOP advice used only by the transformer. During weaving, insert the advice bodies at method entry, at the end of `catch` before `throw;`, and in `finally`, respectively. Only the inserted statements, including ordinary `ILogService` calls, remain at runtime. Keep advice names out of the logging interface. Record elapsed time on exit even after a failure. Do not capture return values.

| Event | Level | Default visibility |
| --- | --- | --- |
| Entry and exit for a method implementing any public interface member | Warn | Included |
| Entry and exit for all other methods | Info | Excluded |
| Exception caught by instrumentation | Error | Included |
| Handwritten detailed diagnostics for complex algorithms | Debug | Excluded |
| Handwritten operational warning | Warn | Included |

Resolve each method against all implemented interfaces, including inherited interfaces and explicit implementations. One matching publicly accessible interface is sufficient for Warn, even on an internal class. Methods implementing only internal interfaces, public methods with no interface mapping, and private helpers use Info. An unrelated public interface on the same class has no effect.

Keep the chosen severity when exporting. The planned Roslyn instrumentation distinguishes `MethodEnter`, `MethodExit`, `MethodException`, `Diagnostic` and `Warning` through `EventType`. Current manual `Warn` calls in all three hosts share `EventType = Warning`. Their message prefixes identify entry and exit. No additional Trace log level is required.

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
