#!/usr/bin/env bash
# Usage: ./startup.sh [app] [runs]
app=${1:-bin/Release/net11.0/linux-x64/publish/snapx-ui}
runs=${2:-10}
times=()
pid=

if [[ -x $app ]]; then cmd=("$app"); else read -ra cmd <<< "$app"; fi

windows() {
    xprop -root _NET_CLIENT_LIST | grep -o '0x[0-9a-f]*'
}

stop() {
    [[ $pid ]] || return 0
    kill "$pid" 2>/dev/null
    for _ in {1..20}; do
        kill -0 "$pid" 2>/dev/null || break
        sleep 0.1
    done
    kill -9 "$pid" 2>/dev/null
    wait "$pid" 2>/dev/null
    pid=
}
trap stop EXIT
trap 'exit 130' INT TERM

for ((i = 1; i <= runs; i++)); do
    before=$(windows)
    start=$(date +%s%N)
    env -u WAYLAND_DISPLAY "${cmd[@]}" >/dev/null 2>&1 &
    pid=$!

    ms=
    while (( $(date +%s%N) - start < 30000000000 )) && kill -0 "$pid" 2>/dev/null; do
        if windows | grep -qvxF "$before"; then
            ms=$(( ($(date +%s%N) - start) / 1000000 ))
            break
        fi
        sleep 0.001
    done

    if [[ $ms ]]; then
        times+=("$ms")
        echo "run $i: $ms ms"
    else
        echo "run $i: no window found"
    fi

    stop
    sleep 1
done

(( ${#times[@]} )) || { echo "no successful runs"; exit 1; }

printf '%s\n' "${times[@]}" | sort -n | awk '
    { t[NR] = $1 }
    END {
        median = NR % 2 ? t[(NR + 1) / 2] : (t[NR / 2] + t[NR / 2 + 1]) / 2
        printf "median: %g ms  (min %d, max %d, %d runs)\n", median, t[1], t[NR], NR
    }'
