# d2-content-compiler

Inputs: D2 1.14d TXT/TBL plus project mapping files.

Outputs:

- base item catalog;
- skills and per-level tables;
- monster catalog and AI archetype tags;
- TreasureClass mapping;
- Runeword/Gem/Rune/Cube catalogs;
- stat mapping coverage report;
- FLARE INI fragments.

The compiler must be deterministic and emit a content revision hash.
