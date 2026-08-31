# Contributing to D2droidNew

## 1. 冻结优先

实现必须服从 `docs/authority/`。发现设计问题时新增 ADR，不允许在功能提交中隐式改变产品边界。

## 2. C++ 约束

FLARE 扩展统一使用 C++98：

- 禁止 C++11 及以上语法；
- 禁止 `auto`、lambda、range-for、`nullptr`、`enum class`、智能指针；
- 显式 `for` 循环；
- 不抛出 C++ 异常；错误使用返回码或结果结构；
- Zig 与 C++ 只通过 `extern "C"`、固定宽度整数、指针和长度交互；
- ABI 结构必须有尺寸和字段偏移测试。

## 3. 模块边界

- FLARE 是唯一运行时权威；
- libd2-item 只生成/展开 D2 物品，不拥有背包、角色、世界和战斗循环；
- Mod 不直接调用 Zig；只能调用 C++ Service；
- PC 工具可以读取原始 D2 格式，Android Runtime 不可以。

## 4. 测试

每个功能至少属于以下一种测试：

- 纯领域单元测试；
- 固定 Seed Golden；
- 存档 round-trip；
- Stat 覆盖率检查；
- Windows FLARE smoke；
- Android arm64 smoke。

任何 shipped 装备包含未映射 Gameplay Stat 时，CI 必须失败，禁止静默忽略。

## 5. 提交粒度

推荐前缀：

- `docs:` 冻结文档、ADR、合同；
- `core:` D2 运行时扩展；
- `rift:` 秘境状态和生成；
- `item:` 装备、孔位、符文与方块；
- `skill:` 技能数据与行为族；
- `asset:` 离线素材转换；
- `android:` Android/SDL/NDK；
- `test:` 测试和 Golden；
- `build:` 构建、CI 与依赖固定。
