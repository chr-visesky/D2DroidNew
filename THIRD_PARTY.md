# Third-party components

## FLARE Engine

- Repository: `flareteam/flare-engine`
- Pin: `620a9e026ab159c5c209f441e49306b2e50b3c7a`
- License: GPL-3.0-or-later
- Role: sole ARPG runtime and Android/SDL shell

## FLARE Game

- Repository: `flareteam/flare-game`
- Pin: `af6eee6d339ac98011864bfe89da837fe7769c28`
- Code/data role: `fantasycore`, reference game shell, regression content
- Upstream art/data license: CC-BY-SA 3.0-or-later as declared upstream

## libd2

- Repository: `jaenster/libd2`
- Pin: `ac4d735e57fcab6a3c356f810bb256da95a93716`
- Clean-room source license: MIT
- Role: `d2-item`, selected `d2-data` and C ABI
- Note: upstream explicitly separates clean-room source from small derived fixtures/blobs. Packaging must make that distinction explicit.

## Game assets

This bootstrap repository contains no Diablo II game archives or converted runtime asset pack. The asset compiler is designed to read a locally supplied installation and generate a local runtime pack.
