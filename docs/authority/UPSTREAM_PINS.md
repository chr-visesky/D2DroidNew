# Upstream pins

Pins captured on 2026-08-31.

| Component | Branch | Commit | Commit date | License/role |
|---|---|---|---|---|
| `flareteam/flare-engine` | `master` | `620a9e026ab159c5c209f441e49306b2e50b3c7a` | 2026-08-24 | GPL-3.0-or-later; sole runtime |
| `flareteam/flare-game` | `master` | `af6eee6d339ac98011864bfe89da837fe7769c28` | 2026-08-08 | game shell, fantasycore, regression content |
| `jaenster/libd2` | `main` | `ac4d735e57fcab6a3c356f810bb256da95a93716` | 2026-08-26 | MIT clean-room source; item/data donor |

## Update policy

1. Never track a moving branch in product builds.
2. Update one upstream at a time.
3. Create an ADR stating required features and expected conflicts.
4. Run domain, ABI, save round-trip, asset, Windows and Android smoke suites.
5. Record the new Commit and content/catalog revision.
6. Keep a rollback tag until the next product Gate is accepted.

## Fork policy

The project may eventually replace the public submodule URL with an owned fork. The pin remains the source-of-truth even after that change. Patches to libd2-item ABI v3 and FLARE runtime extensions should live in owned fork branches, not as untracked local modifications.
