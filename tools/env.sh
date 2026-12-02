# Source from the repository root. All SDK scratch stays in the lane.
export DOTNET_ROOT=/var/home/ray/builds/xp-toolchain/dotnet
export PATH="$DOTNET_ROOT:$PATH"
export NUGET_PACKAGES=/var/home/ray/builds/xp-toolchain/nuget
export DOTNET_CLI_HOME="$PWD/.lane/dotnethome"
export TMPDIR="$PWD/.lane"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export RestoreConfigFile=/var/home/ray/builds/xp-toolchain/nuget.config
export MSBUILDDISABLENODEREUSE=1
export PYTHONDONTWRITEBYTECODE=1
