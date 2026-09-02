const std = @import("std");

pub fn build(b: *std.Build) void {
    const target = b.standardTargetOptions(.{});
    const optimize = b.standardOptimizeOption(.{});
    const libd2 = b.dependency("libd2", .{ .target = target, .optimize = optimize });

    const root_module = b.createModule(.{
        .root_source_file = b.path("src/capi.zig"),
        .target = target,
        .optimize = if (optimize == .Debug) .ReleaseFast else optimize,
    });
    root_module.addImport("d2-game", libd2.module("d2-game"));
    root_module.addImport("d2-item", libd2.module("d2-item"));

    const shared = b.addLibrary(.{
        .name = "d2rules",
        .linkage = .dynamic,
        .root_module = root_module,
    });
    b.installArtifact(shared);
    b.getInstallStep().dependOn(&b.addInstallHeaderFile(b.path("include/d2rules.h"), "d2rules.h").step);

    const tests_module = b.createModule(.{
        .root_source_file = b.path("src/capi.zig"),
        .target = target,
        .optimize = optimize,
    });
    tests_module.addImport("d2-game", libd2.module("d2-game"));
    tests_module.addImport("d2-item", libd2.module("d2-item"));
    const tests = b.addTest(.{ .root_module = tests_module });
    b.step("test", "Run the project-owned D2 rules ABI tests").dependOn(&b.addRunArtifact(tests).step);
}
