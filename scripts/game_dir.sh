#!/usr/bin/env bash
# Locate the ARK: Survival Ascended install. Sourced by build_dino.sh.
# Order: ARK_GAME_DIR -> default Steam path -> remembered config/game_dir ->
# Steam libraries from libraryfolders.vdf -> interactive prompt (TTY only; the
# answer is remembered). Non-TTY runs (batch_build.py, CI) never block: they
# print what was found and fail with the fix.

ARK_GAME_NAME="ARK Survival Ascended"

ark_paks() { [ -d "$1/ShooterGame/Content/Paks" ]; }

ark_vdf_libraries() {
    local vdf
    for vdf in "$HOME/.steam/config/libraryfolders.vdf" \
               "$HOME/.steam/steam/config/libraryfolders.vdf" \
               "$HOME/.local/share/Steam/config/libraryfolders.vdf"; do
        [ -f "$vdf" ] || continue
        sed -n 's/^[[:space:]]*"path"[[:space:]]*"\(.*\)"$/\1/p' "$vdf"
    done | awk '!seen[$0]++'
}

# one candidate install path per line
ark_discover() {
    local lib
    while IFS= read -r lib; do
        [ -n "$lib" ] && ark_paks "$lib/steamapps/common/$ARK_GAME_NAME" && \
            echo "$lib/steamapps/common/$ARK_GAME_NAME"
    done < <(ark_vdf_libraries)
}

ark_resolve_game_dir() {
    local persisted="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/config/game_dir"
    local -a cands=()
    local c

    if [ -n "${ARK_GAME_DIR:-}" ]; then
        ark_paks "$ARK_GAME_DIR" || { echo "ARK_GAME_DIR=$ARK_GAME_DIR has no ShooterGame/Content/Paks" >&2; return 2; }
        return 0
    fi
    if ark_paks "$HOME/.local/share/Steam/steamapps/common/$ARK_GAME_NAME"; then
        export ARK_GAME_DIR="$HOME/.local/share/Steam/steamapps/common/$ARK_GAME_NAME"
        return 0
    fi
    if [ -f "$persisted" ]; then
        local saved; saved="$(head -1 "$persisted")"
        if ark_paks "$saved"; then export ARK_GAME_DIR="$saved"; return 0; fi
        echo "config/game_dir points at '$saved' which has no Paks; searching again" >&2
    fi
    while IFS= read -r c; do cands+=("$c"); done < <(ark_discover)
    if [ "${#cands[@]}" -eq 1 ]; then
        export ARK_GAME_DIR="${cands[0]}"
        return 0
    fi
    if [ ! -t 0 ]; then
        { echo "ARK install not found: set ARK_GAME_DIR to the folder containing ShooterGame/Content/Paks."
          echo "Steam libraries searched: $(ark_vdf_libraries | paste -sd' ' -)${cands[*]:+; candidates: ${cands[*]}}"
        } >&2
        return 2
    fi
    local choice dir tries=0
    while :; do
        tries=$((tries + 1))
        [ "$tries" -gt 3 ] && { echo "no valid ARK install after 3 attempts" >&2; return 2; }
        dir=""
        if [ "${#cands[@]}" -gt 1 ]; then
            echo "multiple ARK installs found:" >&2
            local i
            for i in "${!cands[@]}"; do echo "  $((i + 1))) ${cands[$i]}" >&2; done
            read -r -p "pick [1-${#cands[@]}], or a path, or q: " choice >&2 || return 2
            case "$choice" in
                q|Q) return 2 ;;
                *[!0-9]*|'') dir="$choice" ;;
                *) if [ "$choice" -ge 1 ] && [ "$choice" -le "${#cands[@]}" ]; then dir="${cands[$((choice - 1))]}"; else dir="invalid"; fi ;;
            esac
        else
            read -r -p "ARK install path (folder with ShooterGame/Content/Paks; q quits): " choice >&2 || return 2
            [ "$choice" = q ] && return 2
            dir="$choice"
        fi
        dir="${dir/#\~/$HOME}"
        if [ -n "$dir" ] && ark_paks "$dir"; then
            export ARK_GAME_DIR="$dir"
            local remember="y"
            read -r -p "remember this in config/game_dir? [Y/n] " remember >&2 || remember="y"
            case "$remember" in [nN]*) ;; *) mkdir -p "$(dirname "$persisted")" && printf '%s\n' "$dir" >"$persisted" ;; esac
            return 0
        fi
        echo "not an ARK install: '$dir'" >&2
    done
}
