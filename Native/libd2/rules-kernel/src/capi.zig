//! Project-owned C ABI over evidence-accepted slices of pinned libd2.
//! No Zig types or allocator-owned memory cross the boundary.

const std = @import("std");
const game = @import("d2-game");
const item = @import("d2-item");

pub const abi_version: u32 = 1;
pub const schema_version: u32 = 1;

pub const Error = enum(i32) {
    ok = 0,
    invalid_argument = -1,
    unsupported_schema = -2,
    buffer_too_small = -3,
    data_load_failed = -4,
    out_of_memory = -5,
    skill_not_found = -6,
    not_elemental = -7,
};

pub const D2ItemDropV2 = extern struct {
    kind: u8,
    item_code: [4]u8,
    quality: u8,
    prefix_id: u16,
    suffix_id: u16,
    rare_prefix_ids: [3]u16,
    rare_suffix_ids: [3]u16,
    rare_prefix_name: u16,
    rare_suffix_name: u16,
    unique_id: u16,
    set_id: u16,
    quality_id: u16,
    low_quality_id: u16,
    auto_prefix_id: u16,
    sockets: u8,
    ethereal: u8,
    quantity: i32,
    item_level: i32,
    item_seed: u32,
};

pub const D2StatAtomV1 = extern struct {
    stat: i32,
    layer: i32,
    value: i32,
    source_kind: u16,
    source_index: u16,
};

pub const D2SkillLevelV1 = extern struct {
    skill_id: u16,
    hard_level: i16,
};

pub const D2ElementalCastRequestV1 = extern struct {
    struct_size: u32,
    schema_version: u32,
    skill_id: u16,
    effective_level: i16,
    target_resist: i32,
    rng_low: u32,
    rng_high: u32,
};

pub const D2ElementalCastResultV1 = extern struct {
    struct_size: u32,
    schema_version: u32,
    element: u32,
    damage_min: i32,
    damage_max: i32,
    rolled_damage: i32,
    applied_damage: i32,
    effective_resist: i32,
    rng_low: u32,
    rng_high: u32,
};

pub const D2BasicAttackRequestV1 = extern struct {
    struct_size: u32,
    schema_version: u32,
    attack_rating: i32,
    defender_defense: i32,
    attacker_level: i32,
    defender_level: i32,
    weapon_min_damage: i32,
    weapon_max_damage: i32,
    enhanced_damage_percent: i32,
    defender_flat_reduction: i32,
    defender_physical_resist: i32,
    rng_low: u32,
    rng_high: u32,
};

pub const D2BasicAttackResultV1 = extern struct {
    struct_size: u32,
    schema_version: u32,
    hit: u32,
    blocked: u32,
    chance_to_hit: i32,
    attack_rating: i32,
    defender_defense: i32,
    raw_damage: i32,
    applied_damage: i32,
    elemental_damage: i32,
    rng_low: u32,
    rng_high: u32,
};

comptime {
    const assert = std.debug.assert;
    assert(@sizeOf(D2ItemDropV2) == 52);
    assert(@offsetOf(D2ItemDropV2, "quantity") == 40);
    assert(@offsetOf(D2ItemDropV2, "item_seed") == 48);
    assert(@sizeOf(D2StatAtomV1) == 16);
    assert(@sizeOf(D2SkillLevelV1) == 4);
    assert(@sizeOf(D2ElementalCastRequestV1) == 24);
    assert(@sizeOf(D2ElementalCastResultV1) == 40);
    assert(@sizeOf(D2BasicAttackRequestV1) == 52);
    assert(@sizeOf(D2BasicAttackResultV1) == 48);
}

pub const Context = struct {
    arena: std.heap.ArenaAllocator,
    item_tables: item.Tables,
    skills: game.Skills,
};

fn err(e: Error) i32 {
    return @intFromEnum(e);
}

fn validHeader(struct_size: u32, expected_size: usize, version: u32) bool {
    return struct_size >= expected_size and version == schema_version;
}

export fn d2rules_abi_version() u32 {
    return abi_version;
}

export fn d2rules_create(error_code: ?*i32) ?*Context {
    if (error_code) |out| out.* = err(.ok);
    const page = std.heap.page_allocator;
    const context = page.create(Context) catch {
        if (error_code) |out| out.* = err(.out_of_memory);
        return null;
    };
    context.arena = std.heap.ArenaAllocator.init(page);
    const allocator = context.arena.allocator();
    context.item_tables = item.Tables.load(allocator) catch {
        context.arena.deinit();
        page.destroy(context);
        if (error_code) |out| out.* = err(.data_load_failed);
        return null;
    };
    context.skills = game.Skills.load(allocator) catch {
        context.arena.deinit();
        page.destroy(context);
        if (error_code) |out| out.* = err(.data_load_failed);
        return null;
    };
    return context;
}

export fn d2rules_destroy(context: ?*Context) void {
    const ctx = context orelse return;
    ctx.arena.deinit();
    std.heap.page_allocator.destroy(ctx);
}

fn dropFromC(input: *const D2ItemDropV2) ?item.Drop {
    const kind: item.model.DropKind = switch (input.kind) {
        0 => .none,
        1 => .gold,
        2 => .item,
        3 => .quiver,
        4 => .bodypart,
        else => return null,
    };
    if (input.quality == 0 or input.quality > 9) return null;
    return .{
        .kind = kind,
        .item_code = input.item_code,
        .quality = @enumFromInt(input.quality),
        .prefix_id = input.prefix_id,
        .suffix_id = input.suffix_id,
        .rare_prefix_ids = input.rare_prefix_ids,
        .rare_suffix_ids = input.rare_suffix_ids,
        .rare_prefix_name = input.rare_prefix_name,
        .rare_suffix_name = input.rare_suffix_name,
        .unique_id = input.unique_id,
        .set_id = input.set_id,
        .quality_id = input.quality_id,
        .low_quality_id = input.low_quality_id,
        .auto_prefix_id = input.auto_prefix_id,
        .sockets = input.sockets,
        .ethereal = input.ethereal != 0,
        .quantity = input.quantity,
        .item_level = input.item_level,
        .item_seed = input.item_seed,
    };
}

export fn d2rules_materialize_item_stats_v1(
    context: ?*Context,
    drop: ?*const D2ItemDropV2,
    stats: ?[*]D2StatAtomV1,
    stat_capacity: u32,
    required_stat_count: ?*u32,
) i32 {
    const ctx = context orelse return err(.invalid_argument);
    const input = drop orelse return err(.invalid_argument);
    const required = required_stat_count orelse return err(.invalid_argument);
    required.* = 0;
    if (stat_capacity > 0 and stats == null) return err(.invalid_argument);
    const native_drop = dropFromC(input) orelse return err(.invalid_argument);
    if (native_drop.kind != .item) return err(.invalid_argument);

    var rolled: std.ArrayListUnmanaged(item.properties.RolledStat) = .empty;
    defer rolled.deinit(std.heap.page_allocator);
    var seed = item.Seed.fromValue(native_drop.item_seed);
    item.properties.rollDropStats(std.heap.page_allocator, &rolled, &seed, &ctx.item_tables, &native_drop) catch
        return err(.out_of_memory);

    required.* = @intCast(rolled.items.len);
    if (stat_capacity < rolled.items.len) return err(.buffer_too_small);
    if (rolled.items.len == 0) return err(.ok);
    const output = stats orelse return err(.invalid_argument);
    for (rolled.items, 0..) |value, index| {
        output[index] = .{
            .stat = value.stat,
            .layer = value.layer,
            .value = value.value,
            .source_kind = 2, // D2StatSourceKind.Equipment; caller assigns the equipment slot.
            .source_index = 0,
        };
    }
    return err(.ok);
}

export fn d2rules_elemental_cast_v1(
    context: ?*Context,
    request: ?*const D2ElementalCastRequestV1,
    hard_levels: ?[*]const D2SkillLevelV1,
    hard_level_count: u32,
    result: ?*D2ElementalCastResultV1,
) i32 {
    const ctx = context orelse return err(.invalid_argument);
    const req = request orelse return err(.invalid_argument);
    const out = result orelse return err(.invalid_argument);
    if (!validHeader(req.struct_size, @sizeOf(D2ElementalCastRequestV1), req.schema_version))
        return err(.unsupported_schema);
    if (req.effective_level < 1 or hard_level_count > game.skill.MAX_SKILLS)
        return err(.invalid_argument);
    if (hard_level_count > 0 and hard_levels == null) return err(.invalid_argument);

    const skill_data = ctx.skills.byId(req.skill_id) orelse return err(.skill_not_found);
    if (skill_data.dmg.etype == .none) return err(.not_elemental);

    var book: game.skill.SkillBook = .{};
    if (hard_levels) |levels| {
        for (levels[0..hard_level_count]) |level| {
            if (level.hard_level < 0 or level.skill_id >= game.skill.MAX_SKILLS)
                return err(.invalid_argument);
            book.set(level.skill_id, level.hard_level);
        }
    }

    var synergies: [game.spell.MAX_SYNERGIES]game.spell.Synergy = undefined;
    const cast = game.skill.castElemental(&ctx.skills, book, req.skill_id, req.effective_level, &synergies);
    const bounds = cast.damage();
    var seed = game.Seed.init(req.rng_low, req.rng_high);
    const hit = game.skill.resolveElemental(cast, req.target_resist, &seed);
    out.* = .{
        .struct_size = @sizeOf(D2ElementalCastResultV1),
        .schema_version = schema_version,
        .element = @intFromEnum(hit.element),
        .damage_min = bounds.min,
        .damage_max = bounds.max,
        .rolled_damage = hit.raw,
        .applied_damage = hit.applied,
        .effective_resist = hit.resist,
        .rng_low = seed.low,
        .rng_high = seed.high,
    };
    return err(.ok);
}

export fn d2rules_basic_attack_v1(
    context: ?*Context,
    request: ?*const D2BasicAttackRequestV1,
    result: ?*D2BasicAttackResultV1,
) i32 {
    _ = context orelse return err(.invalid_argument);
    const req = request orelse return err(.invalid_argument);
    const out = result orelse return err(.invalid_argument);
    if (!validHeader(req.struct_size, @sizeOf(D2BasicAttackRequestV1), req.schema_version))
        return err(.unsupported_schema);
    if (req.attack_rating < 0 or req.defender_defense < 0 or req.attacker_level < 1 or
        req.defender_level < 1 or req.weapon_min_damage < 0 or
        req.weapon_max_damage < req.weapon_min_damage)
        return err(.invalid_argument);

    var attacker = game.Unit.init(.monster);
    attacker.set(.level, req.attacker_level);
    attacker.set(.dexterity, 0);
    attacker.set(.tohit, req.attack_rating);
    attacker.weapon = .{ .min_damage = req.weapon_min_damage, .max_damage = req.weapon_max_damage };

    var defender = game.Unit.init(.monster);
    defender.set(.level, req.defender_level);
    defender.set(.dexterity, 0);
    defender.set(.armorclass, req.defender_defense);
    defender.set(.normal_damage_reduction, req.defender_flat_reduction);
    defender.set(.damageresist, req.defender_physical_resist);

    var seed = game.Seed.init(req.rng_low, req.rng_high);
    const attack = game.combat.resolveAttack(&attacker, &defender, &seed, .{
        .ed_percent = req.enhanced_damage_percent,
    });
    out.* = .{
        .struct_size = @sizeOf(D2BasicAttackResultV1),
        .schema_version = schema_version,
        .hit = @intFromBool(attack.hit),
        .blocked = @intFromBool(attack.blocked),
        .chance_to_hit = attack.chance,
        .attack_rating = attack.ar,
        .defender_defense = attack.def,
        .raw_damage = attack.raw_damage,
        .applied_damage = attack.damage,
        .elemental_damage = attack.elem_damage,
        .rng_low = seed.low,
        .rng_high = seed.high,
    };
    return err(.ok);
}

test "P4 probe: item materialization, Fireball, and basic attack are deterministic" {
    var create_error: i32 = 999;
    const context = d2rules_create(&create_error) orelse return error.ContextCreateFailed;
    defer d2rules_destroy(context);
    try std.testing.expectEqual(err(.ok), create_error);

    const unique = D2ItemDropV2{
        .kind = 2,
        .item_code = .{ 'h', 'a', 'x', 0 },
        .quality = 7,
        .prefix_id = 0,
        .suffix_id = 0,
        .rare_prefix_ids = .{ 0, 0, 0 },
        .rare_suffix_ids = .{ 0, 0, 0 },
        .rare_prefix_name = 0,
        .rare_suffix_name = 0,
        .unique_id = 1,
        .set_id = 0,
        .quality_id = 0,
        .low_quality_id = 0,
        .auto_prefix_id = 0,
        .sockets = 0,
        .ethereal = 0,
        .quantity = 0,
        .item_level = 60,
        .item_seed = 0x42,
    };
    var required: u32 = 0;
    try std.testing.expectEqual(err(.buffer_too_small), d2rules_materialize_item_stats_v1(context, &unique, null, 0, &required));
    try std.testing.expect(required > 0);
    var atoms: [32]D2StatAtomV1 = undefined;
    try std.testing.expectEqual(err(.ok), d2rules_materialize_item_stats_v1(context, &unique, &atoms, atoms.len, &required));
    try std.testing.expectEqual(@as(u32, 5), required);
    const expected_atoms = [_]D2StatAtomV1{
        .{ .stat = 0, .layer = 0, .value = 8, .source_kind = 2, .source_index = 0 },
        .{ .stat = 135, .layer = 0, .value = 50, .source_kind = 2, .source_index = 0 },
        .{ .stat = 136, .layer = 0, .value = 20, .source_kind = 2, .source_index = 0 },
        .{ .stat = 18, .layer = 0, .value = 68, .source_kind = 2, .source_index = 0 },
        .{ .stat = 17, .layer = 0, .value = 68, .source_kind = 2, .source_index = 0 },
    };
    for (atoms[0..required], expected_atoms) |actual, expected| {
        try std.testing.expectEqualDeep(expected, actual);
    }

    const fireball_id = context.skills.idByName("Fire Ball") orelse return error.FireballNotFound;
    const fire_bolt_id = context.skills.idByName("Fire Bolt") orelse return error.FireBoltNotFound;
    const meteor_id = context.skills.idByName("Meteor") orelse return error.MeteorNotFound;
    const mastery_id = context.skills.idByName("Fire Mastery") orelse return error.MasteryNotFound;
    const levels = [_]D2SkillLevelV1{
        .{ .skill_id = fireball_id, .hard_level = 20 },
        .{ .skill_id = fire_bolt_id, .hard_level = 20 },
        .{ .skill_id = meteor_id, .hard_level = 20 },
        .{ .skill_id = mastery_id, .hard_level = 10 },
    };
    const cast_request = D2ElementalCastRequestV1{
        .struct_size = @sizeOf(D2ElementalCastRequestV1),
        .schema_version = schema_version,
        .skill_id = fireball_id,
        .effective_level = 25,
        .target_resist = 50,
        .rng_low = 0x12345678,
        .rng_high = 0x29a,
    };
    var cast_result: D2ElementalCastResultV1 = undefined;
    try std.testing.expectEqual(err(.ok), d2rules_elemental_cast_v1(context, &cast_request, &levels, levels.len, &cast_result));
    try std.testing.expectEqual(@as(u16, 47), fireball_id);
    try std.testing.expectEqual(@as(u32, 1), cast_result.element);
    try std.testing.expectEqual(@as(i32, 3656), cast_result.damage_min);
    try std.testing.expectEqual(@as(i32, 4078), cast_result.damage_max);
    try std.testing.expectEqual(@as(i32, 3838), cast_result.rolled_damage);
    try std.testing.expectEqual(@as(i32, 1919), cast_result.applied_damage);
    try std.testing.expectEqual(@as(i32, 50), cast_result.effective_resist);
    try std.testing.expectEqual(@as(u32, 0x03ba0cf2), cast_result.rng_low);
    try std.testing.expectEqual(@as(u32, 0x0797ca94), cast_result.rng_high);

    const attack_request = D2BasicAttackRequestV1{
        .struct_size = @sizeOf(D2BasicAttackRequestV1),
        .schema_version = schema_version,
        .attack_rating = 1200,
        .defender_defense = 800,
        .attacker_level = 25,
        .defender_level = 25,
        .weapon_min_damage = 20,
        .weapon_max_damage = 40,
        .enhanced_damage_percent = 50,
        .defender_flat_reduction = 2,
        .defender_physical_resist = 25,
        .rng_low = 0x12345678,
        .rng_high = 0x29a,
    };
    var attack_result: D2BasicAttackResultV1 = undefined;
    try std.testing.expectEqual(err(.ok), d2rules_basic_attack_v1(context, &attack_request, &attack_result));
    try std.testing.expectEqual(@as(u32, 1), attack_result.hit);
    try std.testing.expectEqual(@as(u32, 0), attack_result.blocked);
    try std.testing.expectEqual(@as(i32, 60), attack_result.chance_to_hit);
    try std.testing.expectEqual(@as(i32, 1200), attack_result.attack_rating);
    try std.testing.expectEqual(@as(i32, 800), attack_result.defender_defense);
    try std.testing.expectEqual(@as(i32, 40), attack_result.raw_damage);
    try std.testing.expectEqual(@as(i32, 29), attack_result.applied_damage);
    try std.testing.expectEqual(@as(i32, 0), attack_result.elemental_damage);
    try std.testing.expectEqual(@as(u32, 0xc437e0ce), attack_result.rng_low);
    try std.testing.expectEqual(@as(u32, 0x018ded5d), attack_result.rng_high);
}
