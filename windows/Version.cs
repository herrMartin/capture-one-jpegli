// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

[assembly: AssemblyProduct("JPEGli")]
[assembly: AssemblyVersion("1.5.0.0")]
[assembly: AssemblyFileVersion("1.5.0.1")]
[assembly: AssemblyInformationalVersion(BuildInfo.Label)]

internal static class BuildInfo {
    public const string Label="1.5.0 Beta 1";
}
