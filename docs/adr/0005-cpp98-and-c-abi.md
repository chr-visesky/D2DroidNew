# ADR-0005: C++98 extension layer and stable C ABI

- Status: Accepted
- Date: 2026-08-31
- Affects: F-018, F-019

## Decision

FLARE 扩展保持 C++98 和无异常构建。Zig libd2-item 通过 C ABI 暴露固定宽度整数、POD 结构、指针、容量与返回码。ABI 必须有 compile-time 尺寸/偏移断言和跨平台 Golden。

## Consequences

- 与 FLARE 上游风格一致；
- Android/Windows 共用代码；
- 不引入 JNI；
- 接口需要显式内存所有权和错误码；
- 开发不得使用 C++11 便利语法。
