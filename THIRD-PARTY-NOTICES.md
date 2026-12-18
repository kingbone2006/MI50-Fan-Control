# Third-party components

The [project MIT license](LICENSE) does not replace the licenses of these components.

- PawnIO installer integration adapted from [thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER, ddcf16c](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER/tree/ddcf16c). [MIT notice](src/MI50FanControl.Installer/Fork-LICENSE.txt).
- [LibreHardwareMonitor 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/3d331e3370efb858411f19511373eff65a218701) — [MPL 2.0](src/Vendor/LHM096/LICENSE), [upstream notices](src/Vendor/LHM096/THIRD-PARTY-NOTICES.txt). Modified library [source](src/Vendor/LHM096) includes IT8772E duty, readback and restore logic, control event changes and .NET 8 x64 build adjustments. Setup also installs the library source as `LHM-Source.zip`.
- [PawnIO modules 0.1.6](https://github.com/namazso/PawnIO.Modules/releases/tag/0.1.6) embedded by LHM: [README](src/Vendor/LHM096/LibreHardwareMonitorLib/Resources/PawnIo/README), [COPYING](src/Vendor/LHM096/LibreHardwareMonitorLib/Resources/PawnIo/COPYING).
- [PawnIO Setup 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0) by namazso, packaged unchanged in the installer, not in the source tree. SHA-256: `1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032`. [Driver project](https://github.com/namazso/PawnIO), [GPL 2.0 text](LICENSES/PawnIO-GPL-2.0.txt). Consult upstream for the source and terms of each component.
- AMD ADL is loaded from the installed AMD graphics driver. The AMD driver and SpeedFan binaries are not shipped here. The self-contained Windows build includes [.NET 8](https://github.com/dotnet/runtime/tree/release/8.0) and NuGet dependencies listed in the project files.
