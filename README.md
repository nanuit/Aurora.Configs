# Aurora.Configs

Configuration files in JSON or in the XML format of .NET, their location, and command line arguments.

```
dotnet add package Aurora.Configs
```

Targets: .NET Framework 4.8 and .NET 6 to 10. License: GPL-3.0-or-later.

## Contents

- [Overview](#overview)
- [JSON configuration](#json-configuration)
- [Location of the file](#location-of-the-file)
- [Encrypted passwords](#encrypted-passwords)
- [XML configuration sections](#xml-configuration-sections)
- [Settings per environment](#settings-per-environment)
- [Command line arguments](#command-line-arguments)
- [Errors](#errors)
- [Known limitations](#known-limitations)

## Overview

| Class | Purpose |
|---|---|
| `ConfigJson<T>` | loads and saves an object as JSON, recommended for new applications |
| `Config`, `ConfigType` | determines the path of the file, encrypts passwords |
| `ConfigFromConfigSection` | reads and writes a section of a .NET configuration file |
| `CustomConfigSection`, `CustomConfigElement` | base classes for sections and elements; hide the internal properties in a property grid |
| `EnvironmentConfig`, `EnvironmentConfigCollection`, `EnvironmentConfigElement` | settings for several environments, for example test and production |
| `CustomConfig` | older base class for .NET configuration files |
| `Param.Arguments` | command line arguments |

## JSON configuration

```csharp
public class Settings
{
    public string Server { get; set; } = "localhost";
    public int Port { get; set; } = 8080;
}
```

```csharp
ConfigJson<Settings> config = new ConfigJson<Settings>(ConfigType.RoamingProfile, "MyApplication", "settings.json");

Settings settings = config.Load();
settings.Port = 9090;
config.Save();
```

This uses `%APPDATA%\MyApplication\settings.json`. If the file does not exist or cannot be read, `Load` returns a new object with the default values. The object is also available as `Configuration`.

If the file is damaged, for example cut off after a crash, `Load` returns the values that could still be read and writes an error to the log. The next `Save` first copies the damaged file to `settings.json.damaged-20261230-120000-000` (date and time) in the same directory. If this copy fails, the file is not overwritten.

Set a single property by its name and save it if it has changed:

```csharp
config.UpdateConfig(nameof(Settings.Port), 9090);
config.UpdateConfig(nameof(Settings.Server), "example.com", doSave: false);
```

`Load` and `Save` also have overloads with type, location and file name. Without a file name they use the name of the class, for example `Settings.json`.

## Location of the file

| `ConfigType` | File |
|---|---|
| `RoamingProfile` | `%APPDATA%\location\file name` |
| `LocalProfile` | `%LOCALAPPDATA%\location\file name` |
| `CommonProfile` | `%ProgramData%\location\file name` |
| `Executeable` | file name in the directory of the application, the location is ignored |
| `Specific` | location and file name combined, or only one of them |
| `EnvironmentVariable` | the location is a text with environment variables, e.g. `%MY_CONFIG%` |
| `Dynamic` | the first one given: `Specific`, `EnvironmentVariable`, `Executeable` |

The directories of the three profiles are created if they are missing; they need a file name. For all other types the directory has to exist.

The path is in `ConfigFilePath`. `SetConfigFile` computes it again for another location. `Config` can be used without loading anything:

```csharp
string path = new Config(ConfigType.LocalProfile, "MyApplication", "state.json").ConfigFilePath;
```

For `EnvironmentVariable` write the percent signs. The name alone is not replaced:

```csharp
Config fromVariable = new Config(ConfigType.EnvironmentVariable, "%MY_CONFIG%", null);
```

## Encrypted passwords

```csharp
Config.AppIdentifier = "key of the application";

string cipher = Config.Encode("user", "password");
string password = Config.Decode(cipher);
```

`AppIdentifier` is the key and has to be set before. The user name is not used. The encryption is described in [Aurora.Crypt](https://github.com/nanuit/Aurora.Crypt), including what it does not protect against.

## XML configuration sections

```csharp
public class ServerSection : CustomConfigSection
{
    [ConfigurationProperty("port", DefaultValue = 8080)]
    public int Port
    {
        get { return (int)this["port"]; }
        set { this["port"] = value; }
    }
}
```

```xml
<configuration>
  <configSections>
    <section name="server" type="MyApplication.ServerSection, MyApplication" />
  </configSections>
  <server port="9090" />
</configuration>
```

```csharp
ConfigFromConfigSection file = new ConfigFromConfigSection(ConfigType.Executeable, "", "MyApplication.config");

ServerSection server = (ServerSection)file.LoadSection("server");
file.UpdateConfig("server", nameof(ServerSection.Port), 9191);
```

`UpdateConfig` saves the file if the value has changed; `SaveSection` saves it explicitly. `ConfigSection` is the last loaded section, `Configuration` the file.

`CustomConfig` is an older alternative. A derived class returns the path in `FullConfigFile()`, `EnvironmentVariable()` or `ConfigFileName()`, which are tried in this order, and the key for `EncodeCredentials` and `DecodeCredentials` in `AppIdentifier()`. The file found is in `ConfigFileToUse`. The constructor calls these methods and throws an exception if there is no file.

## Settings per environment

```csharp
public class ServiceElement : EnvironmentConfigElement
{
    [ConfigurationProperty("url")]
    public string Url
    {
        get { return (string)this["url"]; }
        set { this["url"] = value; }
    }
}

public class ServiceCollection : EnvironmentConfigCollection
{
    protected override ConfigurationElement CreateNewElement()
    {
        return new ServiceElement();
    }
}
```

`CreateNewElement` has to be overridden, the base class returns `null`.

| Member | Purpose |
|---|---|
| `GetEnvironments()` | names of all environments |
| `GetElementforEnvironment(name)` | the element, `null` if there is none; `local` uses `QA` if it is missing |

`EnvironmentConfig` is the base class of a configuration that knows its environment: `GetEnvironment()` determines it, and `EnvironmentOverride` replaces it, for example for tests. The result is in `Environment`.

## Command line arguments

```csharp
// tool.exe input.txt -count 5 --mode=fast /verbose
Arguments arguments = new Arguments(args);

string input = arguments.GetParameter<string>(1);     // "input.txt", the first one has the number 1
int count = arguments.GetParameter<int>("count");     // 5
string mode = arguments["mode"];                      // "fast"
bool verbose = arguments.HasParameter("verbose");     // true
```

- Names start with `-`, `--` or `/` and do not distinguish upper and lower case.
- The value follows after a space or `=`. Quotation marks around it are removed. A `:` is not a separator.
- A name without a value has the value `true`.
- If a name occurs several times, the first value is used.
- `GetParameter` returns the default value of the type if the argument is missing or cannot be converted.

`NameParameterCount` and `IndexedParameterCount` are the numbers of arguments with and without a name, `GetParameterEnumerator` enumerates those without a name.

## Errors

Reading and writing do not throw exceptions: errors are written to the log with NLog. A failed `Save` can only be recognized there. Exceptions are thrown by the constructors and by `SetConfigFile` if the path cannot be determined, for example for a profile without a file name, and by `CustomConfig`.

## Known limitations

- The copy of a damaged file is only made if the same object has loaded the file before. A `Save` without `Load` overwrites it.
- Copies of damaged files are never deleted.
- Call `Load` or set `Configuration` before `Save`, otherwise the file is written empty.
- `ConfigType.Executeable` without a file name uses a file named `.config` in the directory of the application, not the name of the application.
- `ConfigType.Dynamic` does not check whether the file exists. If a file name is given, it is always used alone or with the location.
- `LoadSection` returns `null` the first time if the section is missing, and also if the file does not exist.
- A value cannot start with `-` or `/`: `-n -5` gives two names. Write `-n=-5`. For the same reason a Linux path like `/home/x` is taken for a name.
- `text=value` without a leading `-` is read incorrectly: `value` becomes a name.
- `GetParameter<T>(number)` only works for `string`.
