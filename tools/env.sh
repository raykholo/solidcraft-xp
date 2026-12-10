# Source from the repository root. All SDK scratch stays in the lane.
# XP_TOOLCHAIN: where the .NET SDK, NuGet cache, and nuget.config live (default ~/builds/xp-toolchain).
export DOTNET_ROOT=${XP_TOOLCHAIN:-$HOME/builds/xp-toolchain}/dotnet
export PATH="$DOTNET_ROOT:$PATH"
export NUGET_PACKAGES=${XP_TOOLCHAIN:-$HOME/builds/xp-toolchain}/nuget
export DOTNET_CLI_HOME="$PWD/.lane/dotnethome"
export TMPDIR="$PWD/.lane"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export RestoreConfigFile=${XP_TOOLCHAIN:-$HOME/builds/xp-toolchain}/nuget.config
export MSBUILDDISABLENODEREUSE=1
export PYTHONDONTWRITEBYTECODE=1
