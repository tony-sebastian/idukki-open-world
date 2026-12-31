"""Clothes made for one body carried over to another."""

import body_match
import numpy as np
import pytest


def tube(radius, low, high, rows=24, round_=32):
    a = np.linspace(0, 2 * np.pi, round_, endpoint=False)
    z = np.linspace(low, high, rows)
    p = np.array([(radius * np.cos(t), radius * np.sin(t), h) for h in z for t in a])
    faces = []
    for r in range(rows - 1):
        for k in range(round_):
            q, n = r * round_ + k, r * round_ + (k + 1) % round_
            faces += [(q, n, n + round_), (q, n + round_, q + round_)]
    f = np.array(faces)
    return p, f, np.unique(np.sort(np.r_[f[:, :2], f[:, 1:], f[:, ::2]], axis=1), axis=0)


def on_tube(radius):
    def nearest(points):
        way = np.c_[points[:, :2] / np.linalg.norm(points[:, :2], axis=1, keepdims=True), np.zeros(len(points))]
        return np.c_[way[:, :2] * radius, points[:, 2]], way

    return nearest


Z = np.array([0, 0, 1.0])
BONE = [(np.zeros(3), Z, np.zeros(3), 1.2 * Z)]


def test_a_longer_and_thicker_limb():
    thin, *_ = tube(0.05, 0, 1)
    thick, *_ = tube(0.075, 0, 1.2)
    one = np.ones((len(thin), 1))
    girth = body_match.girths(thin, one, thick, one, BONE)
    assert girth == pytest.approx([1.5])
    assert body_match.by_bones(thin, one, BONE, girth) == pytest.approx(thick, abs=1e-9)


def test_a_limb_is_as_thick_wherever_its_bone_was_put():
    limb, *_ = tube(0.05, 0, 1)
    assert body_match.round_its_middle(limb, np.array([0.02, 0.01, 0]), Z) == pytest.approx(0.05)


def test_skin_settles_on_the_new_body():
    skin, faces, edges = tube(0.05, 0, 1)
    laid, sure = body_match.settle(skin, faces, edges, on_tube(0.08))
    assert sure.all()
    assert np.linalg.norm(laid[:, :2], axis=1) == pytest.approx(np.full(len(laid), 0.08), abs=0.002)


def test_layers_keep_their_order_and_their_distance():
    skin, *_ = tube(0.05, 0, 1, rows=40)
    moved = np.c_[skin[:, :2] * 0.6, np.zeros(len(skin))]  # he has become 3 cm thicker all round
    one = np.ones((len(skin), 1))
    for off in (0.003, 0.008, 0.016):
        cloth, _, edges = tube(0.05 + off, 0.2, 0.8, rows=30, round_=48)
        out = body_match.carried(cloth, np.ones((len(cloth), 1)), skin, one, moved)
        was, _ = body_match.distance(cloth, on_tube(0.05))
        out = body_match.same_distance(out, edges, was, on_tube(0.08))
        assert np.linalg.norm(out[:, :2], axis=1) == pytest.approx(np.full(len(out), 0.08 + off), abs=0.0004)


def test_a_sleeve_does_not_follow_his_ribs():
    arm, *_ = tube(0.04, 0, 1)
    ribs = arm + np.array([0.09, 0, 0])  # close beside the arm
    skin = np.r_[arm, ribs]
    weights = np.r_[np.tile([1.0, 0], (len(arm), 1)), np.tile([0, 1.0], (len(ribs), 1))]
    moved = np.r_[np.zeros_like(arm), np.tile([0.05, 0, 0], (len(ribs), 1))]
    sleeve, *_ = tube(0.045, 0.3, 0.7)
    out = body_match.carried(sleeve, np.tile([1.0, 0], (len(sleeve), 1)), skin, weights, moved)
    assert np.abs(out - sleeve).max() < 0.004


def test_both_sides_of_a_cloth_stay_in_one_place():
    cloth, _, edges = tube(0.06, 0.2, 0.8)
    both = np.r_[cloth, cloth]
    out = body_match.same_distance(both, np.r_[edges, edges + len(cloth)], np.full(len(both), 0.01), on_tube(0.08))
    assert out[: len(cloth)] == pytest.approx(out[len(cloth) :])


def test_a_shoe_goes_with_a_longer_foot_that_is_turned_out():
    r = np.random.default_rng(3)
    foot = np.c_[r.uniform(-0.04, 0.04, 4000), r.uniform(-0.12, 0.12, 4000), np.zeros(4000)]
    a = np.radians(20)
    turn = np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1]])
    longer = (foot * [1.1, 1.2, 1]) @ turn.T + [0.1, 0.02, 0]
    sole = np.array([(0, -0.12, -0.02), (0, 0.12, -0.02), (0.04, 0, -0.005)])
    out = body_match.on_footprint(sole, body_match.footprint(foot), body_match.footprint(longer))
    assert out == pytest.approx((sole * [1.1, 1.2, 1]) @ turn.T + [0.1, 0.02, 0], abs=0.003)


def test_a_shoe_made_on_a_foot_with_its_toes_down_lies_flat_under_a_flat_foot():
    r = np.random.default_rng(4)
    flat = np.c_[r.uniform(-0.04, 0.04, 9000), r.uniform(-0.12, 0.12, 9000), np.zeros(9000)]
    tilted = flat + np.c_[np.zeros((9000, 2)), 0.1 * flat[:, 1]]  # the toes, at -Y, are lower
    sole = np.array([(0, y, 0.1 * y - 0.01) for y in np.linspace(-0.1, 0.1, 5)])
    out = body_match.on_footprint(sole, body_match.footprint(tilted), body_match.footprint(flat))
    assert out[:, 2] == pytest.approx(np.full(5, -0.01), abs=0.002)


def test_a_sole_tells_its_slope_whatever_its_straps_do():
    y = np.linspace(-0.13, 0.13, 20)
    rim = np.array([(x, v, 0.05 * v + z) for v in y for x in (-0.04, 0.04) for z in (0.0, -0.019)])
    strap = np.array([(0, v, 0.05) for v in np.linspace(-0.09, -0.02, 12)])
    foot = (np.zeros(2), np.array([0, -1.0]), np.array([1.0, 0]), 0.13, 0.04, 0.0, 0.0)
    assert body_match.top_of_a_sole(np.r_[rim, strap], foot) == pytest.approx((0.0, -0.05 * 0.13), abs=0.0006)
