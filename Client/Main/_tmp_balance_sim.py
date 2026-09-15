# -*- coding: utf-8 -*-
"""Balance search: tie=enemy win; enemies skip empty rooms."""
from __future__ import print_function
import random


def simulate_once(civilians, enemies, nights, strikes_per_enemy, rng):
    """
    nights: list of (rooms, beds_per_room)
    - civilians randomly occupy distinct beds
    - enemies observe empty rooms and only strike beds in non-empty rooms
    - excess civilians (alive > total beds) die for free
    """
    alive = civilians
    dead = 0
    for rooms, bpr in nights:
        if alive <= 0:
            break
        total_beds = rooms * bpr
        if total_beds <= 0:
            dead += alive
            alive = 0
            break

        exposed = max(0, alive - total_beds)
        if exposed:
            alive -= exposed
            dead += exposed
        if alive <= 0:
            break

        # place alive civilians on distinct beds
        chosen = rng.sample(range(total_beds), alive)
        occupied = set(chosen)

        # room occupancy
        room_has_player = [False] * rooms
        for bed in occupied:
            room_has_player[bed // bpr] = True

        # strike pool = beds in non-empty rooms
        pool = []
        for r in range(rooms):
            if room_has_player[r]:
                base = r * bpr
                pool.extend(range(base, base + bpr))

        if not pool:
            continue

        k = min(strikes_per_enemy * enemies, len(pool))
        targets = rng.sample(pool, k)
        hits = 0
        for t in targets:
            if t in occupied:
                hits += 1
        alive -= hits
        dead += hits

    return dead, alive


def eval_config(civilians, enemies, nights, strikes=2, n=20000, seed=0):
    rng = random.Random(seed)
    e_win = 0
    kill_sum = 0
    for _ in range(n):
        dead, alive = simulate_once(civilians, enemies, nights, strikes, rng)
        kill_sum += dead
        # 平局算夜魔赢: dead >= alive
        if dead >= alive:
            e_win += 1
    e_rate = e_win / float(n)
    c_rate = 1.0 - e_rate
    return c_rate, e_rate, kill_sum / float(n), abs(e_rate - 0.5)


def fmt_nights(nights):
    parts = []
    for rooms, bpr in nights:
        parts.append("%dx%d=%d" % (rooms, bpr, rooms * bpr))
    return " -> ".join(parts)


def main():
    # decreasing schedules: (rooms, beds_per_room) x 3 nights
    schedules = []
    # keep 4 beds/room, shrink rooms
    room_seqs = [
        (8, 8, 8),
        (8, 7, 6),
        (8, 6, 4),
        (8, 5, 3),
        (8, 4, 2),
        (7, 5, 3),
        (6, 6, 4),
        (6, 4, 3),
        (6, 4, 2),
        (5, 4, 3),
        (5, 3, 2),
        (4, 4, 3),
        (4, 3, 2),
        (4, 2, 2),
        (3, 3, 2),
        (3, 2, 2),
        (2, 2, 2),
    ]
    for bpr in (4, 3, 2):
        for rs in room_seqs:
            schedules.append(tuple((r, bpr) for r in rs))

    # also shrink beds_per_room over nights with fixed/decreasing rooms
    mixed = [
        ((8, 4), (6, 4), (4, 4)),
        ((8, 4), (6, 3), (4, 2)),
        ((8, 4), (5, 4), (3, 4)),
        ((8, 4), (4, 4), (2, 4)),
        ((8, 4), (6, 4), (3, 3)),
        ((8, 4), (4, 3), (2, 2)),
        ((6, 4), (4, 4), (3, 3)),
        ((6, 4), (4, 3), (2, 2)),
        ((5, 4), (4, 3), (3, 2)),
        ((4, 4), (3, 4), (2, 3)),
        ((8, 3), (6, 3), (4, 3)),
        ((8, 4), (8, 3), (8, 2)),
        ((8, 4), (8, 2), (4, 2)),
        ((7, 4), (5, 3), (3, 2)),
        ((6, 3), (4, 3), (2, 3)),
        ((5, 3), (4, 2), (3, 2)),
    ]
    schedules.extend(mixed)

    # dedupe
    uniq = []
    seen = set()
    for s in schedules:
        if s not in seen:
            seen.add(s)
            uniq.append(s)
    schedules = uniq

    modes = [(6, 5), (10, 8), (15, 12), (20, 16)]
    print("schedules:", len(schedules), flush=True)
    print("规则: 平局=夜魔胜; 夜魔排除无人房间后再随机打床; 每夜魔2次打击", flush=True)

    shortlist = {}
    print("\n=== 粗筛 n=12000 ===", flush=True)
    for total, civ in modes:
        rows = []
        max_ene = max(1, civ // 2)
        for ene in range(1, max_ene + 1):
            for nights in schedules:
                # night1 must fit all civilians
                r0, b0 = nights[0]
                if r0 * b0 < civ:
                    continue
                c, e, ek, fair = eval_config(civ, ene, nights, n=12000, seed=1)
                rows.append((fair, abs(c - e), ene, nights, c, e, ek))
        rows.sort()
        shortlist[total] = rows[:25]
        print("\n%d人 平民%d 最佳10:" % (total, civ), flush=True)
        for fair, gap, ene, nights, c, e, ek in rows[:10]:
            print(
                "  夜魔%d | %s | 平民%.1f%% 夜魔%.1f%% Ek%.2f"
                % (ene, fmt_nights(nights), c * 100, e * 100, ek),
                flush=True,
            )

    print("\n=== 精炼 n=80000 ===", flush=True)
    recs = []
    for total, civ in modes:
        print("\n--- %d人 ---" % total, flush=True)
        refined = []
        seen_k = set()
        for item in shortlist[total]:
            ene, nights = item[2], item[3]
            key = (ene, nights)
            if key in seen_k:
                continue
            seen_k.add(key)
            c, e, ek, fair = eval_config(civ, ene, nights, n=80000, seed=42)
            refined.append((fair, ene, nights, c, e, ek))
        refined.sort()
        for fair, ene, nights, c, e, ek in refined[:8]:
            print(
                "  夜魔%d | %s | 平民%.1f%% 夜魔%.1f%% Ek%.2f fair%.1f"
                % (ene, fmt_nights(nights), c * 100, e * 100, ek, fair * 100),
                flush=True,
            )
        recs.append((total, civ, refined[0]))

    print("\n\n===== 推荐方案 =====", flush=True)
    for total, civ, best in recs:
        fair, ene, nights, c, e, ek = best
        print(
            "%d人局: 夜魔%d / 平民%d\n"
            "  房间配置: %s\n"
            "  胜率: 平民 %.1f%% | 夜魔 %.1f%% | 期望击杀 %.2f\n"
            % (total, ene, civ, fmt_nights(nights), c * 100, e * 100, ek),
            flush=True,
        )


if __name__ == "__main__":
    main()
