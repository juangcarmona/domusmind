using System.Text.Json;
using DomusMind.Node.Protocol;
using DomusMind.Node.Telemetry;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Polling;

internal static class ExecutionFailure
{
    internal static void Record(ILogger logger, Guid id, LocalExecutionMessage message)
    {
        if (message.State == "Succeeded") return;
        string? code = null;
        if (message.Body is { Length: > 0 and <= 131072 })
        {
            try
            {
                var result = JsonSerializer.Deserialize(message.Body, LocalExecutionJson.Default.LocalEngineResult);
                if (result is { Succeeded: false }) code = result.FailureCode;
            }
            catch (JsonException) { }
        }
        NodeLog.ExecutionFailed(logger, id, code switch
        {
            "executor_unavailable" or "preparation_tests_unverified" or "execution_unknown" or "execution_cancelled"
                or "engine_exit" or "engine_error" or "engine_incomplete" or "engine_empty" or "engine_result_invalid"
                or "engine_failed" or "journal_uncertain" or "worker_identity_refused" or "preparation_input_refused"
                or "workspace_not_empty" or "preparation_workspace_refused" or "engine_json_invalid" or "runtime_cancelled"
                or "engine_io_failed" or "engine_start_failed" or "engine_protocol_invalid" => code,
            _ => "execution_unknown"
        });
    }
}
