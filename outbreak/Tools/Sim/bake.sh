#!/bin/bash
# Works out the navigation of the levels again. Needed after every change to a level.
cd "$(dirname "$0")/Cli" && dotnet build --nologo -v q | grep -E " error " ; dotnet bin/Debug/net8.0/outbreak-cli.dll bake ../../../Assets/OUTBREAK/Resources/Nav
