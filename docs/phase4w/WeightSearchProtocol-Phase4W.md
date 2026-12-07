# Weight search protocol

Six bounded deterministic methods: FixedBaseline, PresetComparison, ConstrainedGridSearch, CoordinateSearch, SeededRandomSearch (explicit xorshift32), LocalSensitivity. Weights sum100, range5..35, step5. This execution registers budget16 per method/fold and seed335. Grid is budget-bounded and not claimed exhaustive. All distinct attempted weights, failures and quality reasons persist, including nonwinners. Each fold fits inner Train component parameters, uses purged inner validation to select weights, then refits parameters on full Train before outer Validation. OOS never selects.

[
  {
    "Method": "FixedBaseline",
    "Constraints": {
      "Minimum": 5,
      "Maximum": 35,
      "Step": 5
    },
    "Budget": 16,
    "Seed": 335,
    "RegisteredAt": "2017-12-31T18:00:00+00:00",
    "StartedAt": "2020-11-16T18:00:00+00:00"
  },
  {
    "Method": "PresetComparison",
    "Constraints": {
      "Minimum": 5,
      "Maximum": 35,
      "Step": 5
    },
    "Budget": 16,
    "Seed": 335,
    "RegisteredAt": "2017-12-31T18:00:00+00:00",
    "StartedAt": "2020-11-16T18:00:00+00:00"
  },
  {
    "Method": "ConstrainedGridSearch",
    "Constraints": {
      "Minimum": 5,
      "Maximum": 35,
      "Step": 5
    },
    "Budget": 16,
    "Seed": 335,
    "RegisteredAt": "2017-12-31T18:00:00+00:00",
    "StartedAt": "2020-11-16T18:00:00+00:00"
  },
  {
    "Method": "CoordinateSearch",
    "Constraints": {
      "Minimum": 5,
      "Maximum": 35,
      "Step": 5
    },
    "Budget": 16,
    "Seed": 335,
    "RegisteredAt": "2017-12-31T18:00:00+00:00",
    "StartedAt": "2020-11-16T18:00:00+00:00"
  },
  {
    "Method": "SeededRandomSearch",
    "Constraints": {
      "Minimum": 5,
      "Maximum": 35,
      "Step": 5
    },
    "Budget": 16,
    "Seed": 335,
    "RegisteredAt": "2017-12-31T18:00:00+00:00",
    "StartedAt": "2020-11-16T18:00:00+00:00"
  },
  {
    "Method": "LocalSensitivity",
    "Constraints": {
      "Minimum": 5,
      "Maximum": 35,
      "Step": 5
    },
    "Budget": 16,
    "Seed": 335,
    "RegisteredAt": "2017-12-31T18:00:00+00:00",
    "StartedAt": "2020-11-16T18:00:00+00:00"
  }
]
