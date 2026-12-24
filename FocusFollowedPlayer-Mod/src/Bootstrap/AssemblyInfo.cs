// AssemblyInfo.cs - The unit tests see the internal pure rules straight from this project in quality runs ...

using System.Reflection;
using System.Runtime.CompilerServices;
using FocusFollowedPlayer.Bootstrap;

// The unit tests see the internal pure rules straight from this project in quality runs (Stryker mutates THIS code,
// test-quality.ps1).
[assembly: InternalsVisibleTo("FocusFollowedPlayer.UnitTests")]
[assembly: AssemblyVersion(Plugin.ModVersion + ".0")] // one source: ModVersion (Sonar S3904)
