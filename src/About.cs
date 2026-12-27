using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

#if SETUP
[assembly: AssemblyTitle("Pet Cursor Setup")]
#else
[assembly: AssemblyTitle("Pet Cursor")]
#endif
[assembly: AssemblyDescription("A cute pet that is your mouse pointer")]
[assembly: AssemblyProduct("Pet Cursor")]
[assembly: AssemblyCompany("Pet Cursor")]
[assembly: AssemblyCopyright("Pet Cursor 2026")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: ComVisible(false)]
// tells Windows Presentation Foundation to use its newest behaviour, such as staying sharp on every monitor
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
