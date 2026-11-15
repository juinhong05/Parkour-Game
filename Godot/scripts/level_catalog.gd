extends RefCounted

# Array order is the saved campaign order. Append new levels to preserve records.
const LEVELS := [
	{"name": "Foundations", "difficulty": "Beginner", "district": "Harbor District", "count": 15, "width": 6.0, "accent": "43c8ab", "deck": "526773", "facade": "c0cbd0", "glass": "284e61", "style": 0},
	{"name": "Precision", "difficulty": "Intermediate", "district": "Old Quarter", "count": 18, "width": 5.2, "accent": "e6aa4c", "deck": "626972", "facade": "a77767", "glass": "344c50", "style": 1},
	{"name": "Summit", "difficulty": "Advanced", "district": "Civic Heights", "count": 21, "width": 4.4, "accent": "e57895", "deck": "505c70", "facade": "b2b8c5", "glass": "38556d", "style": 2},
	{"name": "Sky Garden", "difficulty": "Expert", "district": "Botanical Terraces", "count": 24, "width": 4.2, "accent": "a1d65e", "deck": "566d65", "facade": "c8d0bd", "glass": "315b54", "style": 3},
	{"name": "Foundry", "difficulty": "Expert+", "district": "Industrial Exchange", "count": 27, "width": 3.9, "accent": "ffc65a", "deck": "53565c", "facade": "827e79", "glass": "39464f", "style": 4},
	{"name": "Glassline", "difficulty": "Master", "district": "Financial Spires", "count": 30, "width": 3.6, "accent": "66d9ef", "deck": "4a6077", "facade": "819bac", "glass": "214b65", "style": 5},
]

static func restore_records(saved: Array) -> Array:
	var records: Array = []
	for i in range(LEVELS.size()):
		var value: Variant = saved[i] if i < saved.size() else -1.0
		records.append(float(value) if (value is float or value is int) and float(value) > 0 else -1.0)
	return records
