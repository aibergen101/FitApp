"""Builds the JSON seed files the app loads into its SQLite database on first run.
Usage: python tools/build_seed.py"""
import json, os, sys
sys.path.insert(0, os.path.dirname(__file__))
from exercise_content import EXERCISES
from food_content import FOODS

out = os.path.join(os.path.dirname(__file__), "..", "src", "FitApp", "Data", "Seed")
os.makedirs(out, exist_ok=True)

ex = []
for e in EXERCISES:
    item = {k: e[k] for k in ("key", "group", "equipment", "sets", "reps")}
    item["texts"] = {}
    for lang in ("en", "ar", "tr", "fr"):
        name, steps, tips, mistakes = e[lang]
        item["texts"][lang] = {"name": name, "steps": steps, "tips": tips, "mistakes": mistakes}
    ex.append(item)
json.dump(ex, open(os.path.join(out, "exercises.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

cols = ["nameEn", "nameAr", "nameTr", "nameFr", "kcal", "protein", "carbs", "fat", "fiber",
        "vitaminA", "vitaminC", "vitaminD", "calcium", "iron", "potassium"]
foods = [dict(zip(cols, f)) for f in FOODS]
json.dump(foods, open(os.path.join(out, "foods.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(ex), "exercises,", len(foods), "foods")
