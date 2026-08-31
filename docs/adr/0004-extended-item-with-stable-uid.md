# ADR-0004: Keep FLARE Extended ItemID and add a stable instance UID

- Status: Accepted
- Date: 2026-08-31
- Affects: F-014, F-015, F-016, F-021

## Decision

继续复用 FLARE Extended Item 机制，不全面重写 Inventory。每件装备增加 D2ItemInstanceData 和稳定 Instance UID。ItemSelector 统一处理底材、类型、品质、Set、Tag 和精确实例匹配。

## Consequences

- 背包、装备、仓库、商店和 Loot 可继续复用；
- 必须扩展 SaveLoad；
- 必须修复 Extended Item 无法按 parent/base 查询的问题；
- 动态 Item 生命周期和空闲 ID 回收需要明确管理；
- 首版不支持多尺寸占格。
