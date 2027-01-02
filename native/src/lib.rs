//! Optional native Rust helpers for Mobile RP.
//!
//! Every entry point is a plain C ABI function with caller-owned buffers and
//! no allocation returned across the boundary. C# has an identical pure-C#
//! fallback for every function (see `game/Assets/Scripts/Native/`).
//!
//! ABI version: 1 (bump when any struct layout or function contract changes).

use std::cmp::Ordering;
use std::collections::BinaryHeap;
use std::panic::{catch_unwind, AssertUnwindSafe};

pub const ABI_VERSION: u32 = 1;
pub const ACTION_COUNT: usize = 13;

pub const ERR_NULL: i32 = -1;
pub const ERR_RANGE: i32 = -2;
pub const ERR_BUFFER: i32 = -3;
pub const ERR_NO_PATH: i32 = -4;
pub const ERR_PANIC: i32 = -100;

/// Action order must match UtilityAI and the C# fallback:
/// Walk, Sit, Work, Shop, Talk, Eat, Drive, Flee, CallPolice, Fight,
/// Complain, Laugh, Gossip.
pub const ACTION_WALK: usize = 0;
pub const ACTION_SIT: usize = 1;
pub const ACTION_WORK: usize = 2;
pub const ACTION_SHOP: usize = 3;
pub const ACTION_TALK: usize = 4;
pub const ACTION_EAT: usize = 5;
pub const ACTION_DRIVE: usize = 6;
pub const ACTION_FLEE: usize = 7;
pub const ACTION_CALL_POLICE: usize = 8;
pub const ACTION_FIGHT: usize = 9;
pub const ACTION_COMPLAIN: usize = 10;
pub const ACTION_LAUGH: usize = 11;
pub const ACTION_GOSSIP: usize = 12;

pub const JOB_TAXI_DRIVER: i32 = 1;
pub const MOOD_HAPPY: i32 = 0;
pub const MOOD_ANNOYED: i32 = 2;
pub const MOOD_ANGRY: i32 = 3;
pub const MOOD_SCARED: i32 = 4;

/// One NPC's inputs for utility scoring. Layout matches C# `NpcScoreInput`
/// (8 f32 followed by 2 i32, 40 bytes, alignment 4).
#[repr(C)]
#[derive(Clone, Copy, Debug, Default)]
pub struct NpcScoreInput {
    pub hunger: f32,
    pub energy: f32,
    pub social: f32,
    pub extraversion: f32,
    pub honesty: f32,
    pub bravery: f32,
    pub curiosity: f32,
    pub hour: f32,
    pub mood: i32,
    pub job: i32,
}

/// One NPC's inputs for daily schedule selection. Layout matches C#
/// `ScheduleInput` (5 f32 followed by 1 i32, 24 bytes).
#[repr(C)]
#[derive(Clone, Copy, Debug, Default)]
pub struct ScheduleInput {
    pub hour: f32,
    pub home_x: f32,
    pub home_z: f32,
    pub work_x: f32,
    pub work_z: f32,
    pub job: i32,
}

/// Result of a schedule update. Layout matches C# `ScheduleOutput`.
#[repr(C)]
#[derive(Clone, Copy, Debug, Default)]
pub struct ScheduleOutput {
    pub index: i32,
    pub activity: i32,
    pub target_x: f32,
    pub target_z: f32,
    pub entry_count: i32,
}

pub const ACTIVITY_SLEEP: i32 = 0;
pub const ACTIVITY_EAT: i32 = 1;
pub const ACTIVITY_WORK: i32 = 2;
pub const ACTIVITY_SHOP: i32 = 3;
pub const ACTIVITY_SOCIAL: i32 = 4;
pub const SCHEDULE_ENTRY_COUNT: i32 = 6;

/// Utility AI scoring, identical to UtilityAI.Score* methods.
pub fn score_npc(input: &NpcScoreInput) -> [f32; ACTION_COUNT] {
    let mut scores = [0.0f32; ACTION_COUNT];
    let work_start = if input.job == JOB_TAXI_DRIVER { 6.0 } else { 9.0 };
    let work_end = work_start + 8.0;
    let is_work_time = input.hour >= work_start && input.hour < work_end;

    scores[ACTION_WALK] = if input.social < 30.0 { 0.3 } else { 0.1 };
    scores[ACTION_SIT] = if input.energy < 40.0 { 0.5 } else { 0.05 };
    scores[ACTION_WORK] = if is_work_time { 0.8 } else { 0.0 };
    scores[ACTION_SHOP] = if input.hunger < 30.0 && !is_work_time { 0.6 } else { 0.1 };
    scores[ACTION_TALK] = if input.social < 40.0 && input.extraversion > 0.5 { 0.4 } else { 0.1 };
    scores[ACTION_EAT] = if input.hunger < 25.0 { 0.9 } else { 0.0 };
    scores[ACTION_DRIVE] = if input.job == JOB_TAXI_DRIVER && is_work_time { 0.7 } else { 0.0 };
    scores[ACTION_FLEE] = if input.mood == MOOD_SCARED { 0.95 } else { 0.0 };
    scores[ACTION_CALL_POLICE] = if input.mood == MOOD_SCARED && input.honesty > 0.6 { 0.7 } else { 0.0 };
    scores[ACTION_FIGHT] = if input.mood == MOOD_ANGRY && input.bravery > 0.7 { 0.6 } else { 0.0 };
    scores[ACTION_COMPLAIN] = if input.mood == MOOD_ANNOYED { 0.5 } else { 0.0 };
    scores[ACTION_LAUGH] = if input.mood == MOOD_HAPPY && input.extraversion > 0.5 { 0.3 } else { 0.0 };
    scores[ACTION_GOSSIP] = if input.social < 50.0 && input.curiosity > 0.5 { 0.35 } else { 0.0 };
    scores
}

#[inline]
fn schedule_entry(index: i32, work_start: f32, home_x: f32, home_z: f32, work_x: f32, work_z: f32) -> (f32, f32, i32, f32, f32) {
    let work_end = work_start + 8.0;
    match index {
        0 => (0.0, 7.0, ACTIVITY_SLEEP, home_x, home_z),
        1 => (7.0, work_start, ACTIVITY_EAT, home_x, home_z),
        2 => (work_start, work_end, ACTIVITY_WORK, work_x, work_z),
        3 => (work_end, work_end + 2.0, ACTIVITY_SHOP, work_x, work_z),
        4 => (work_end + 2.0, 22.0, ACTIVITY_SOCIAL, home_x, home_z),
        _ => (22.0, 24.0, ACTIVITY_SLEEP, home_x, home_z),
    }
}

/// Daily-schedule update matching NPCDataFactory.GenerateSchedule entries.
pub fn update_schedule(input: &ScheduleInput) -> ScheduleOutput {
    let hour = {
        let wrapped = input.hour % 24.0;
        if wrapped < 0.0 {
            wrapped + 24.0
        } else {
            wrapped
        }
    };
    let work_start = if input.job == JOB_TAXI_DRIVER { 6.0 } else { 9.0 };
    let mut chosen: i32 = 0;
    for i in 0..SCHEDULE_ENTRY_COUNT {
        let (start, end, _, _, _) = schedule_entry(i, work_start, input.home_x, input.home_z, input.work_x, input.work_z);
        // Later entries win when early entries overlap (e.g. taxi work starts at 6
        // while the generic 0-7 sleep block also covers that hour).
        if hour >= start && hour < end {
            chosen = i;
        }
    }
    let (_, _, activity, target_x, target_z) = schedule_entry(
        chosen, work_start, input.home_x, input.home_z, input.work_x, input.work_z,
    );
    ScheduleOutput {
        index: chosen,
        activity,
        target_x,
        target_z,
        entry_count: SCHEDULE_ENTRY_COUNT,
    }
}

/// Deterministic chunk load/unload planning.
/// `loaded` contains (x, z) pairs in the order the caller tracks them.
/// Returns (to_load, to_unload); load order is x from -radius..=radius then z from -radius..=radius.
pub fn plan_chunks(
    player_x: i32,
    player_z: i32,
    radius: i32,
    loaded: &[(i32, i32)],
) -> Result<(Vec<(i32, i32)>, Vec<(i32, i32)>), i32> {
    if !(0..=64).contains(&radius) {
        return Err(ERR_RANGE);
    }
    if player_x.abs() > 10_000_000 || player_z.abs() > 10_000_000 {
        return Err(ERR_RANGE);
    }
    let mut to_load = Vec::new();
    let side = 2 * radius + 1;
    if loaded.len() > 1_000_000 {
        return Err(ERR_RANGE);
    }
    // Linear membership keeps this dependency-free and is fast for small sets.
    for dx in -radius..=radius {
        for dz in -radius..=radius {
            let candidate = (player_x + dx, player_z + dz);
            if !loaded.contains(&candidate) {
                to_load.push(candidate);
            }
        }
    }
    let mut to_unload = Vec::new();
    for &(cx, cz) in loaded {
        let in_x = (cx - player_x).abs() <= radius;
        let in_z = (cz - player_z).abs() <= radius;
        if !(in_x && in_z) {
            to_unload.push((cx, cz));
        }
    }
    let _ = side;
    Ok((to_load, to_unload))
}

#[derive(Clone, Copy, Eq, PartialEq)]
struct OpenNode {
    f: i32,
    h: i32,
    x: i32,
    y: i32,
    g: i32,
}

impl Ord for OpenNode {
    fn cmp(&self, other: &Self) -> Ordering {
        // Reverse so BinaryHeap (max-heap) pops the lowest f, then lowest h,
        // then lowest y, then lowest x (same as the C# binary heap).
        other.f.cmp(&self.f)
            .then_with(|| other.h.cmp(&self.h))
            .then_with(|| other.y.cmp(&self.y))
            .then_with(|| other.x.cmp(&self.x))
    }
}

impl PartialOrd for OpenNode {
    fn partial_cmp(&self, other: &Self) -> Option<Ordering> {
        Some(self.cmp(other))
    }
}

#[inline]
fn heuristic(dx: i32, dy: i32) -> i32 {
    let ax = dx.abs();
    let ay = dy.abs();
    let (max, min) = if ax >= ay { (ax, ay) } else { (ay, ax) };
    10 * max + 4 * min
}

/// A* on a 4/8-connected grid. `blocked` uses index y * width + x (0 = free).
/// Returns the path cells as (x, y) pairs including start and goal, or Err(code).
pub fn astar(
    width: i32,
    height: i32,
    blocked: &[u8],
    start_x: i32,
    start_y: i32,
    goal_x: i32,
    goal_y: i32,
    allow_diagonal: bool,
) -> Result<Vec<(i32, i32)>, i32> {
    if width <= 0 || height <= 0 || width > 4096 || height > 4096 {
        return Err(ERR_RANGE);
    }
    let total = (width as usize).checked_mul(height as usize).ok_or(ERR_RANGE)?;
    if blocked.len() != total {
        return Err(ERR_RANGE);
    }
    if start_x < 0 || start_y < 0 || goal_x < 0 || goal_y < 0
        || start_x >= width || start_y >= height || goal_x >= width || goal_y >= height
    {
        return Err(ERR_RANGE);
    }
    let start_idx = (start_y as usize) * (width as usize) + (start_x as usize);
    let goal_idx = (goal_y as usize) * (width as usize) + (goal_x as usize);
    if blocked[start_idx] != 0 || blocked[goal_idx] != 0 {
        return Err(ERR_NO_PATH);
    }
    if start_idx == goal_idx {
        return Ok(vec![(start_x, start_y)]);
    }

    let mut g_scores = vec![i32::MAX; total];
    let mut came_from = vec![i32::MAX; total];
    let mut heap: BinaryHeap<OpenNode> = BinaryHeap::new();
    g_scores[start_idx] = 0;
    let h0 = heuristic(goal_x - start_x, goal_y - start_y);
    heap.push(OpenNode { f: h0, h: h0, x: start_x, y: start_y, g: 0 });

    let mut dirs: Vec<(i32, i32, i32)> = vec![
        (1, 0, 10), (0, 1, 10), (-1, 0, 10), (0, -1, 10),
    ];
    if allow_diagonal {
        dirs.extend_from_slice(&[(1, 1, 14), (-1, 1, 14), (-1, -1, 14), (1, -1, 14)]);
    }

    while let Some(node) = heap.pop() {
        let idx = (node.y as usize) * (width as usize) + (node.x as usize);
        if node.g > g_scores[idx] {
            continue;
        }
        if idx == goal_idx {
            let mut path = Vec::new();
            let mut current = goal_idx;
            loop {
                let cx = (current % (width as usize)) as i32;
                let cy = (current / (width as usize)) as i32;
                path.push((cx, cy));
                if current == start_idx {
                    break;
                }
                let prev = came_from[current];
                if prev == i32::MAX {
                    return Err(ERR_NO_PATH);
                }
                current = prev as usize;
            }
            path.reverse();
            return Ok(path);
        }
        for &(dx, dy, cost) in &dirs {
            let nx = node.x + dx;
            let ny = node.y + dy;
            if nx < 0 || ny < 0 || nx >= width || ny >= height {
                continue;
            }
            let nidx = (ny as usize) * (width as usize) + (nx as usize);
            if blocked[nidx] != 0 {
                continue;
            }
            if dx != 0 && dy != 0 {
                // No corner cutting: both adjacent cardinal cells must be free.
                let side_a = (node.y as usize) * (width as usize) + (nx as usize);
                let side_b = (ny as usize) * (width as usize) + (node.x as usize);
                if blocked[side_a] != 0 || blocked[side_b] != 0 {
                    continue;
                }
            }
            let tentative = node.g.saturating_add(cost);
            if tentative < g_scores[nidx] {
                g_scores[nidx] = tentative;
                came_from[nidx] = idx as i32;
                let h = heuristic(goal_x - nx, goal_y - ny);
                heap.push(OpenNode { f: tentative + h, h, x: nx, y: ny, g: tentative });
            }
        }
    }
    Err(ERR_NO_PATH)
}

// ---------- C ABI exports ----------

#[no_mangle]
pub extern "C" fn mrp_abi_version() -> u32 {
    ABI_VERSION
}

#[no_mangle]
pub unsafe extern "C" fn mrp_score_npcs(
    inputs: *const NpcScoreInput,
    count: i32,
    out_scores: *mut f32,
    out_capacity: i32,
) -> i32 {
    let result = catch_unwind(AssertUnwindSafe(|| {
        if inputs.is_null() || out_scores.is_null() {
            return ERR_NULL;
        }
        if count < 0 || out_capacity < 0 {
            return ERR_RANGE;
        }
        let count = count as usize;
        let capacity = out_capacity as usize;
        let needed = match count.checked_mul(ACTION_COUNT) {
            Some(value) => value,
            None => return ERR_RANGE,
        };
        if capacity < needed {
            return ERR_BUFFER;
        }
        let input_slice = std::slice::from_raw_parts(inputs, count);
        let output_slice = std::slice::from_raw_parts_mut(out_scores, needed);
        for (i, input) in input_slice.iter().enumerate() {
            let scores = score_npc(input);
            output_slice[i * ACTION_COUNT..(i + 1) * ACTION_COUNT].copy_from_slice(&scores);
        }
        count as i32
    }));
    result.unwrap_or(ERR_PANIC)
}

#[no_mangle]
pub unsafe extern "C" fn mrp_update_schedules(
    inputs: *const ScheduleInput,
    count: i32,
    outputs: *mut ScheduleOutput,
    out_capacity: i32,
) -> i32 {
    let result = catch_unwind(AssertUnwindSafe(|| {
        if inputs.is_null() || outputs.is_null() {
            return ERR_NULL;
        }
        if count < 0 || out_capacity < count {
            return ERR_RANGE;
        }
        let count = count as usize;
        let input_slice = std::slice::from_raw_parts(inputs, count);
        let output_slice = std::slice::from_raw_parts_mut(outputs, count);
        for (i, input) in input_slice.iter().enumerate() {
            output_slice[i] = update_schedule(input);
        }
        count as i32
    }));
    result.unwrap_or(ERR_PANIC)
}

#[no_mangle]
pub unsafe extern "C" fn mrp_plan_chunks(
    player_x: i32,
    player_z: i32,
    radius: i32,
    loaded_xy: *const i32,
    loaded_count: i32,
    load_out_xy: *mut i32,
    load_capacity: i32,
    unload_out_xy: *mut i32,
    unload_capacity: i32,
    out_load_count: *mut i32,
    out_unload_count: *mut i32,
) -> i32 {
    let result = catch_unwind(AssertUnwindSafe(|| {
        if out_load_count.is_null() || out_unload_count.is_null() {
            return ERR_NULL;
        }
        *out_load_count = 0;
        *out_unload_count = 0;
        if loaded_count < 0 || load_capacity < 0 || unload_capacity < 0 {
            return ERR_RANGE;
        }
        if loaded_count > 0 && loaded_xy.is_null() {
            return ERR_NULL;
        }
        let loaded_slice = if loaded_count > 0 {
            std::slice::from_raw_parts(loaded_xy, (loaded_count as usize) * 2)
        } else {
            &[]
        };
        let mut loaded = Vec::with_capacity(loaded_count as usize);
        for pair in loaded_slice.chunks_exact(2) {
            loaded.push((pair[0], pair[1]));
        }
        let (to_load, to_unload) = match plan_chunks(player_x, player_z, radius, &loaded) {
            Ok(value) => value,
            Err(code) => return code,
        };
        if to_load.len() > load_capacity as usize || to_unload.len() > unload_capacity as usize {
            return ERR_BUFFER;
        }
        if !to_load.is_empty() && load_out_xy.is_null() {
            return ERR_NULL;
        }
        if !to_unload.is_empty() && unload_out_xy.is_null() {
            return ERR_NULL;
        }
        if !to_load.is_empty() {
            let out = std::slice::from_raw_parts_mut(load_out_xy, to_load.len() * 2);
            for (i, &(x, z)) in to_load.iter().enumerate() {
                out[i * 2] = x;
                out[i * 2 + 1] = z;
            }
        }
        if !to_unload.is_empty() {
            let out = std::slice::from_raw_parts_mut(unload_out_xy, to_unload.len() * 2);
            for (i, &(x, z)) in to_unload.iter().enumerate() {
                out[i * 2] = x;
                out[i * 2 + 1] = z;
            }
        }
        *out_load_count = to_load.len() as i32;
        *out_unload_count = to_unload.len() as i32;
        0
    }));
    result.unwrap_or(ERR_PANIC)
}

#[no_mangle]
pub unsafe extern "C" fn mrp_astar(
    width: i32,
    height: i32,
    blocked: *const u8,
    blocked_len: i32,
    start_x: i32,
    start_y: i32,
    goal_x: i32,
    goal_y: i32,
    allow_diagonal: i32,
    out_path_xy: *mut i32,
    out_capacity: i32,
) -> i32 {
    let result = catch_unwind(AssertUnwindSafe(|| {
        if blocked.is_null() || out_path_xy.is_null() {
            return ERR_NULL;
        }
        if width <= 0 || height <= 0 || blocked_len < 0 || out_capacity < 0 {
            return ERR_RANGE;
        }
        let total = match (width as usize).checked_mul(height as usize) {
            Some(value) if value == blocked_len as usize => value,
            _ => return ERR_RANGE,
        };
        let blocked_slice = std::slice::from_raw_parts(blocked, total);
        let path = match astar(
            width, height, blocked_slice, start_x, start_y, goal_x, goal_y, allow_diagonal != 0,
        ) {
            Ok(value) => value,
            Err(code) => return code,
        };
        if path.len() > out_capacity as usize {
            return ERR_BUFFER;
        }
        let out = std::slice::from_raw_parts_mut(out_path_xy, path.len() * 2);
        for (i, &(x, y)) in path.iter().enumerate() {
            out[i * 2] = x;
            out[i * 2 + 1] = y;
        }
        path.len() as i32
    }));
    result.unwrap_or(ERR_PANIC)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn abi_version_is_one() {
        assert_eq!(mrp_abi_version(), 1);
    }

    #[test]
    fn struct_sizes_match_csharp_layout() {
        assert_eq!(std::mem::size_of::<NpcScoreInput>(), 40);
        assert_eq!(std::mem::size_of::<ScheduleInput>(), 24);
        assert_eq!(std::mem::size_of::<ScheduleOutput>(), 20);
    }

    #[test]
    fn scoring_matches_utility_ai_rules() {
        let input = NpcScoreInput {
            hunger: 20.0, energy: 30.0, social: 25.0, extraversion: 0.8, honesty: 0.9,
            bravery: 0.8, curiosity: 0.9, hour: 10.0, mood: MOOD_ANGRY, job: JOB_TAXI_DRIVER,
        };
        let scores = score_npc(&input);
        assert_eq!(scores.len(), ACTION_COUNT);
        assert!((scores[ACTION_WALK] - 0.3).abs() < 1e-6);
        assert!((scores[ACTION_SIT] - 0.5).abs() < 1e-6);
        assert!((scores[ACTION_WORK] - 0.8).abs() < 1e-6);
        assert!((scores[ACTION_SHOP] - 0.1).abs() < 1e-6); // work time blocks shop
        assert!((scores[ACTION_TALK] - 0.4).abs() < 1e-6);
        assert!((scores[ACTION_EAT] - 0.9).abs() < 1e-6);
        assert!((scores[ACTION_DRIVE] - 0.7).abs() < 1e-6);
        assert!((scores[ACTION_FIGHT] - 0.6).abs() < 1e-6);
        assert!((scores[ACTION_GOSSIP] - 0.35).abs() < 1e-6);
        assert_eq!(scores[ACTION_FLEE], 0.0);
    }

    #[test]
    fn schedule_matches_expected_entries() {
        let base = ScheduleInput {
            hour: 10.0, home_x: 1.0, home_z: 2.0, work_x: 10.0, work_z: 20.0, job: 0,
        };
        let out = update_schedule(&base);
        assert_eq!(out.index, 2);
        assert_eq!(out.activity, ACTIVITY_WORK);
        assert_eq!((out.target_x, out.target_z), (10.0, 20.0));
        assert_eq!(out.entry_count, 6);

        let night = update_schedule(&ScheduleInput { hour: 23.5, ..base });
        assert_eq!(night.index, 5);
        assert_eq!(night.activity, ACTIVITY_SLEEP);
        assert_eq!((night.target_x, night.target_z), (1.0, 2.0));

        let taxi_morning = update_schedule(&ScheduleInput { hour: 6.5, job: JOB_TAXI_DRIVER, ..base });
        assert_eq!(taxi_morning.index, 2);
        assert_eq!(taxi_morning.activity, ACTIVITY_WORK);

        let wrapped = update_schedule(&ScheduleInput { hour: -1.0, ..base });
        assert_eq!(wrapped.index, 5);
    }

    #[test]
    fn chunk_plan_keeps_radius_and_unloads_far() {
        let loaded = vec![(0, 0), (1, 0), (2, 0), (5, 5)];
        let (to_load, to_unload) = plan_chunks(0, 0, 1, &loaded).unwrap();
        assert!(to_load.contains(&(0, 1)));
        assert!(to_load.iter().all(|&(x, z)| x >= -1 && x <= 1 && z >= -1 && z <= 1));
        assert!(!to_load.contains(&(0, 0)));
        assert_eq!(to_unload, vec![(2, 0), (5, 5)]);
        assert!(plan_chunks(0, 0, -1, &loaded).is_err());
    }

    #[test]
    fn astar_finds_shortest_paths_and_respects_walls() {
        // 5x5 open grid.
        let blocked = vec![0u8; 25];
        let path = astar(5, 5, &blocked, 0, 0, 4, 0, false).unwrap();
        assert_eq!(path.len(), 5);
        assert_eq!(*path.first().unwrap(), (0, 0));
        assert_eq!(*path.last().unwrap(), (4, 0));

        // Diagonal path on open grid should be shorter.
        let diag = astar(5, 5, &blocked, 0, 0, 4, 4, true).unwrap();
        assert_eq!(diag.len(), 5);

        // Wall with a gap at y=2.
        let mut wall = vec![0u8; 25];
        for y in 0..5 {
            if y != 2 {
                wall[y * 5 + 2] = 1;
            }
        }
        let detour = astar(5, 5, &wall, 0, 0, 4, 0, true).unwrap();
        assert_eq!(*detour.last().unwrap(), (4, 0));
        assert!(detour.len() > 5);
        // No corner cutting: diagonal moves must not squeeze past the wall gap corners unsafely.
        for pair in detour.windows(2) {
            assert!((pair[0].0 - pair[1].0).abs() <= 1 && (pair[0].1 - pair[1].1).abs() <= 1);
        }

        // Fully blocked wall means no path.
        let mut full_wall = vec![0u8; 25];
        for y in 0..5 {
            full_wall[y * 5 + 2] = 1;
        }
        assert_eq!(astar(5, 5, &full_wall, 0, 0, 4, 0, false), Err(ERR_NO_PATH));
        assert_eq!(astar(5, 5, &full_wall, -1, 0, 4, 0, false), Err(ERR_RANGE));
    }

    #[test]
    fn ffi_round_trips() {
        let inputs = [
            NpcScoreInput { hunger: 10.0, hour: 10.0, job: JOB_TAXI_DRIVER, ..Default::default() },
            NpcScoreInput { hunger: 90.0, hour: 20.0, mood: MOOD_HAPPY, extraversion: 0.9, ..Default::default() },
        ];
        let mut scores = [0.0f32; 26];
        let count = unsafe { mrp_score_npcs(inputs.as_ptr(), 2, scores.as_mut_ptr(), 26) };
        assert_eq!(count, 2);
        assert!((scores[ACTION_EAT] - 0.9).abs() < 1e-6);
        assert!((scores[ACTION_COUNT + ACTION_LAUGH] - 0.3).abs() < 1e-6);

        let mut schedule_out = [ScheduleOutput::default(); 1];
        let sched_in = [ScheduleInput { hour: 12.0, job: 0, ..Default::default() }];
        let sched_count = unsafe { mrp_update_schedules(sched_in.as_ptr(), 1, schedule_out.as_mut_ptr(), 1) };
        assert_eq!(sched_count, 1);
        assert_eq!(schedule_out[0].index, 2);

        let loaded = [0, 0, 9, 9];
        let mut load_out = [0i32; 18];
        let mut unload_out = [0i32; 4];
        let mut load_count = 0i32;
        let mut unload_count = 0i32;
        let code = unsafe {
            mrp_plan_chunks(0, 0, 1, loaded.as_ptr(), 2, load_out.as_mut_ptr(), 9,
                unload_out.as_mut_ptr(), 2, &mut load_count, &mut unload_count)
        };
        assert_eq!(code, 0);
        assert_eq!(load_count, 8);
        assert_eq!(unload_count, 1);
        assert_eq!(&unload_out[0..2], &[9, 9]);

        let blocked = [0u8; 9];
        let mut path = [0i32; 32];
        let len = unsafe { mrp_astar(3, 3, blocked.as_ptr(), 9, 0, 0, 2, 2, 0, path.as_mut_ptr(), 16) };
        assert_eq!(len, 5);
        assert_eq!(&path[0..2], &[0, 0]);
    }
}
