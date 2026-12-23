#!/bin/bash
# autoplay.sh [프레임마다 돌릴 걸음=60] [버릇 번호=1] [처음부터=true]
# 봇과 자동 플레이를 한 파일로 합쳐 플레이 중인 에디터에서 돌린다. 진행은 Captures/autoplay.log에 남는다.
cd "$(dirname "$0")/.." || exit 1
P="$(pwd -W 2>/dev/null || pwd)"
out=AgentScripts/AutoPlay.gen.cs
{
  echo 'using System; using System.Collections.Generic; using System.IO; using System.Reflection; using UnityEditor; using UnityEngine; using Maengnori; using Maengnori.Core;'
  grep -v '^using ' Tools/BalanceSim/Bot.cs | sed 's/g\.Still(/AutoPlay.Still(/; s/sealed class Bot/public sealed class Bot/; s/sealed class Profile/public sealed class Profile/'
  cat AgentScripts/AutoPlay.part.cs
} > $out
unity command script run --file $out --entry AutoPlay.Begin --args "[${1:-60},${2:-1},${3:-true}]" --project-path "$P"
rm -f $out
