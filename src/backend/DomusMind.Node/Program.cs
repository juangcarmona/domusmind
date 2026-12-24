using DomusMind.Node.Policy;

// Slice 1: the program only checks a policy file and reports its version and hash. The poller arrives in slice 3.
if (args.Length == 2 && args[0] == "check-policy")
{
    var state = PolicyLoader.Load(args[1]);
    Console.WriteLine($"policy version={state.Info.Version} hash={state.Info.Hash} usable={state.Policy is not null}");
    return state.Policy is null ? 1 : 0;
}

Console.Error.WriteLine("usage: domusmind-node check-policy <path>");
return 2;
