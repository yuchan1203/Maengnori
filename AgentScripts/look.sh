#!/bin/bash
# 화면을 골라 만들어 찍는다. 에디터에서 프로젝트를 열어 둔 채 쓴다. 그림은 Captures/look에 남는다.
#   look.sh start                         시험용 저장(check.json)으로 소리를 끄고 놀이를 켠다
#   look.sh start after|finale            끝까지 논 견본(Tools/Samples)을 시험용 저장에 옮겨 놓고 켠다
#   look.sh "이름|부를 것,부를 것;이름|..."   걸음마다 화면을 만들어 찍는다. 부를 것은 Debug.cs와 Tour.part.cs에 있다
#   look.sh soak [걸음=90]                 창과 장면을 뒤섞어 여닫으며 오류를 모은다(90걸음에 40초쯤)
#   look.sh stop                          놀이를 끄고 원래 저장과 소리로 돌린다
# 보기: look.sh "sky|DebugState.Act4,DebugUi.Sky;big|Tour.Size3,DebugUi.None,DebugUi.Still;title|DebugUi.None,Tour.Title"
cd "$(dirname "$0")/.." || exit 1
P="$(pwd -W 2>/dev/null || pwd)"
gen=AgentScripts/Tour.gen.cs
done_=Captures/look/done
{
  echo 'using System; using System.Collections; using System.IO; using System.Reflection; using UnityEngine; using UnityEngine.UIElements; using Maengnori; using Maengnori.Core;'
  grep -hv '^using ' AgentScripts/Debug.cs AgentScripts/Tour.part.cs
} > $gen
trap 'rm -f $gen' EXIT
run() { unity command "script run" --file $gen --entry "$1" --args "$2" --project-path "$P" --no-banner --no-pager 2>&1 | grep -i "^result\|error" | cut -c1-300; }
play() { unity command "editor.playmode $1" --project-path "$P" --no-banner --no-pager >/dev/null 2>&1; }
wait_() { for _ in $(seq 1 $1); do [ -f $done_ ] && return; sleep 0.5; done; echo "아직 끝나지 않았다"; }
case "$1" in
  start) play stop; sleep 1; said=$(run Tour.Save '["check.json"]'); echo "$said"
    # 손잡이 스크립트가 컴파일되지 않으면 기다려도 켜지지 않는다
    if echo "$said" | grep -q "error"; then exit 1; fi
    if [ -n "$2" ]; then
      box="$USERPROFILE/AppData/LocalLow/Maengnori/맥놀이"
      rm -f "$box/check.json.bak"; cp "Tools/Samples/$2.json" "$box/check.json" || exit 1
    fi
    play start
    for _ in $(seq 1 30); do run Tour.State '[]' | grep -q "playing=True host=True" && echo "켰다" && exit; sleep 1; done; echo "켜지지 않았다"; exit 1 ;;
  stop) play stop; run Tour.Save '[""]' ;;
  soak) rm -f $done_; run Tour.Soak "[${2:-90}]"; wait_ $(( ${2:-90} + 40 )); cat Captures/look/soak.txt ;;
  *) rm -f $done_; run Tour.Go "[\"$1\"]"; wait_ 160; ls Captures/look ;;
esac
