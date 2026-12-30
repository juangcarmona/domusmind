"""Run actual .NET processes over one synthetic PostgreSQL database; never contacts Telegram."""
import concurrent.futures
import json
import os
import pathlib
import subprocess
import uuid

folder = pathlib.Path(__file__).resolve().parent
subprocess.run(["dotnet", "build", str(folder), "--nologo"], check=True, stdout=subprocess.DEVNULL)
dll = folder / "bin/Debug/net10.0/DomusMind.ReceiverContinuityProbe.dll"
environment = os.environ.copy()
assert environment.get("DOMUSMIND_TEST_POSTGRES"), "Set an isolated PostgreSQL connection."


def invoke(*arguments):
    completed = subprocess.run(["dotnet", str(dll), *arguments], env=environment,
                               check=True, capture_output=True, text=True)
    return json.loads(completed.stdout.strip().splitlines()[-1]) if completed.stdout.strip() else None


prepared = invoke("prepare")
environment["RECEIVER_PROBE_DB"] = environment["DOMUSMIND_TEST_POSTGRES"] + ";Database=" + prepared["database"]
now = "2026-12-14T03:01:01Z"
owners = [str(uuid.uuid4()), str(uuid.uuid4())]
try:
    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
        acquired = list(pool.map(lambda owner: invoke("acquire", owner, now), owners))
    assert sum(result["acquired"] for result in acquired) == 1, acquired
    winner = next(i for i, result in enumerate(acquired) if result["acquired"])
    epoch = str(acquired[winner]["epoch"])
    assert acquired[winner]["cursor"] == prepared["cursor"]
    assert invoke("renew", prepared["owner"], now, str(prepared["epoch"]))["renewed"] == 0
    resumed = invoke("resume", owners[winner], "2026-12-14T03:01:02Z", epoch)
    assert resumed["state"] == "Verified" and resumed["evidence"] == int(epoch), resumed
    assert resumed["grantCount"] == 1 and resumed["jobState"] == "Enabled", resumed
    assert resumed["jobRevision"] == prepared["jobRevision"] and resumed["occurrence"] == prepared["occurrence"], resumed
    assert resumed["generation"] == prepared["generation"], resumed
    assert resumed["oldState"] == "Failed" and not resumed["oldPayload"], resumed
    print(json.dumps({"result": "passed", "competingProcesses": 2, "leaseWinners": 1,
                      "oldOwnerRenewed": False, "confirmedCursorPreserved": True,
                      "newProcessRevalidated": True, "jobAndGrantPreserved": True,
                      "interruptedExecutionClosed": True}))
finally:
    invoke("cleanup", owners[0], now)
