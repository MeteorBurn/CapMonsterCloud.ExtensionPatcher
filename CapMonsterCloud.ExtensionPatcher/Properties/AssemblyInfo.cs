using System.Reflection;
using System.Runtime.InteropServices;

// General Information about an assembly is controlled through the following 
// set of attributes. Change these attribute values to modify the information
// associated with an assembly.
[assembly: AssemblyTitle("CapMonsterCloud.ExtensionPatcher")]
[assembly: AssemblyDescription("Automatic Chrome extension patcher for CapMonsterCloud.ExtensionPatcher API key configuration")]
[assembly: AssemblyCompany("Meteorburn")]
[assembly: AssemblyProduct("CapMonsterCloud.ExtensionPatcher")]
[assembly: AssemblyCopyright("Copyright © Meteorburn 2026")]
[assembly: AssemblyConfiguration("Release")]
[assembly: AssemblyCulture("")]

#if !DEBUG
[assembly: Obfuscation(Feature = "require eazfuscator.net version >= 2026.3")]
[assembly: Obfuscation(Feature = "string encryption", Exclude = false)]
[assembly: Obfuscation(Feature = "encrypt resources [compress]", Exclude = false)]
[assembly: Obfuscation(Feature = "code control flow obfuscation", Exclude = false)]
[assembly: Obfuscation(Feature = "apply to type ChromeExtensionModifier.Program: apply to member * when method or constructor: virtualization", Exclude = false)]
[assembly: Obfuscation(Feature = "apply to type ChromeExtensionModifier.Program: apply to member * when field and not const: virtualization", Exclude = false)]

// Protobuf resolves field properties, Has* properties and Clear* methods by name.
[assembly: Obfuscation(Feature = "apply to type CrxFile.*: apply to member * when public and property: renaming", Exclude = true)]
[assembly: Obfuscation(Feature = "apply to type CrxFile.*: apply to member Clear* when public and method: renaming", Exclude = true)]
#endif

[assembly: Obfuscation(Feature = "embed Google.Protobuf.dll", Exclude = false)]
[assembly: Obfuscation(Feature = "embed Newtonsoft.Json.dll", Exclude = false)]
[assembly: Obfuscation(Feature = "embed System.Buffers.dll", Exclude = false)]
[assembly: Obfuscation(Feature = "embed System.Memory.dll", Exclude = false)]
[assembly: Obfuscation(Feature = "embed System.Numerics.Vectors.dll", Exclude = false)]
[assembly: Obfuscation(Feature = "embed System.Runtime.CompilerServices.Unsafe.dll", Exclude = false)]


// Setting ComVisible to false makes the types in this assembly not visible 
// to COM components.  If you need to access a type in this assembly from 
// COM, set the ComVisible attribute to true on that type.
[assembly: ComVisible(false)]

// The following GUID is for the ID of the typelib if this project is exposed to COM
[assembly: Guid("FDF73C84-B534-400A-A3D2-784106BBF9A1")]

[assembly: AssemblyVersion("1.2601.15.1")]
[assembly: AssemblyFileVersion("1.2601.15.1")]
