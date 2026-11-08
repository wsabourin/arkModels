#!/usr/bin/env bash
# Fetch the ACL sources the CUE4Parse natives build against.
# ACL pins rtm d333385; the build uses rtm 4e3f0ef (std::bit_cast feature-test fix
# needed by current compilers), so that pin is re-applied after the recursive init.
set -euo pipefail
cd "$(dirname "$0")/.."
ACL=third_party/CUE4Parse/CUE4Parse-Natives/ACL/external/acl
git submodule update --init "$ACL"
git -C "$ACL" submodule update --init external/rtm
git -C "$ACL/external/rtm" fetch --quiet origin
git -C "$ACL/external/rtm" checkout --quiet 4e3f0efb4335b1c0b26f62cd881331fec5284925
echo "ACL $(git -C "$ACL" rev-parse --short HEAD), rtm $(git -C "$ACL/external/rtm" rev-parse --short HEAD)"
