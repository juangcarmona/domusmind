using System.Text.Json;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

if (args is not ["relay"] || !OperatingSystem.IsLinux()) return 2;
var result = await OpenCodeRelay.RunAsync(CancellationToken.None);
Console.WriteLine(JsonSerializer.Serialize(result, LocalExecutionJson.Default.LocalEngineResult));
return result.Succeeded ? 0 : 1;
