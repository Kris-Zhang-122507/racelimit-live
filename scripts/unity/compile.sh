#!/bin/sh
# checks that the package compiles, with and without URP (needs mono's mcs): sh scripts/unity/compile.sh
cd "$(dirname "$0")"; for d in "" "-define:RL_URP"; do mcs -langversion:7.2 $d -target:library -out:/tmp/racelimit.dll stubs/*.cs ../../unity/com.racelimit.game/Runtime/*.cs ../../unity/com.racelimit.game/Editor/*.cs 2>&1 | grep -E "error|Compil"; done
