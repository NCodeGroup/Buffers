// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Buffers.AotSmoke;

/// <summary>
/// Runs every check and reports each result on the console.
/// </summary>
internal static class Smoke
{
    /// <summary>
    /// Returns the process exit code: 0 when every check passes, 1 when any fails.
    /// </summary>
    public static int Run()
    {
        var failures = 0;
        (string Name, Action Run)[][] groups =
        [
            SecretChecks.All,
            WriterChecks.All,
            TextChecks.All,
            PoolChecks.All,
        ];

        foreach (var group in groups)
        {
            foreach (var (name, run) in group)
            {
                try
                {
                    run();
                    Console.WriteLine($"PASS {name}");
                }
                catch (CheckFailedException exception)
                {
                    Console.WriteLine($"FAIL {name}: {exception.Message}");
                    failures++;
                }
            }
        }

        Console.WriteLine(failures == 0 ? "AOT smoke: PASSED" : $"AOT smoke: FAILED ({failures})");
        return failures == 0 ? 0 : 1;
    }
}
