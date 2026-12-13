// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Buffers.AotSmoke;

/// <summary>
/// The exception a failed smoke check throws.
/// </summary>
internal sealed class CheckFailedException(string message) : Exception(message);
