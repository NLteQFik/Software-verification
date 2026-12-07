import csv
import json
from pathlib import Path

import matplotlib.pyplot as plt

EVIDENCE = Path("Docs/Materials/Evidence/Lab5")
profiles = [
    ("baseline", 1, EVIDENCE / "baseline_stats.csv"),
    ("load20", 20, EVIDENCE / "load_stats.csv"),
    ("stress40", 40, EVIDENCE / "stress_40_stats.csv"),
    ("stress50", 50, EVIDENCE / "stress_50_stats.csv"),
    ("stress80", 80, EVIDENCE / "stress_80_stats.csv"),
    ("stress120", 120, EVIDENCE / "stress_120_stats.csv"),
    ("stress200", 200, EVIDENCE / "stress_200_stats.csv"),
    ("stress400", 400, EVIDENCE / "stress_400_stats.csv"),
    ("stress800", 800, EVIDENCE / "stress_800_stats.csv"),
    ("stress1600", 1600, EVIDENCE / "stress_1600_stats.csv"),
]

summary = []
for name, users, path in profiles:
    rows = list(csv.DictReader(path.open(encoding="utf-8-sig")))
    aggregated = next(row for row in rows if row["Name"] == "Aggregated")
    summary.append(
        {
            "profile": name,
            "users": users,
            "requests": int(aggregated["Request Count"]),
            "failures": int(aggregated["Failure Count"]),
            "rps": round(float(aggregated["Requests/s"]), 2),
            "avgMs": round(float(aggregated["Average Response Time"]), 2),
            "p50": float(aggregated["50%"]),
            "p95": float(aggregated["95%"]),
            "p99": float(aggregated["99%"]),
            "max": round(float(aggregated["Max Response Time"]), 2),
            "errorRate": round(
                int(aggregated["Failure Count"]) / max(int(aggregated["Request Count"]), 1) * 100,
                2,
            ),
        }
    )

(EVIDENCE / "load-summary.json").write_text(
    json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8"
)

users = [item["users"] for item in summary]
p95 = [item["p95"] for item in summary]
rps = [item["rps"] for item in summary]
errors = [item["errorRate"] for item in summary]

fig, axes = plt.subplots(1, 2, figsize=(13, 5))
axes[0].plot(users, p95, marker="o", color="#c0392b", label="p95, мс")
axes[0].axhline(500, color="#e67e22", linestyle="--", label="NFR-01: 500 мс")
axes[0].set_xscale("log")
axes[0].set_xlabel("Одновременные пользователи (log scale)")
axes[0].set_ylabel("Время отклика p95, мс")
axes[0].set_title("Время отклика от нагрузки")
axes[0].grid(True, alpha=0.3)
axes[0].legend()

axes[1].plot(users, rps, marker="o", color="#2471a3", label="RPS")
axes[1].set_xscale("log")
axes[1].set_xlabel("Одновременные пользователи (log scale)")
axes[1].set_ylabel("Запросов в секунду")
axes[1].set_title("Пропускная способность")
axes[1].grid(True, alpha=0.3)
axes[1].legend()

fig.tight_layout()
fig.savefig(EVIDENCE / "load-chart.png", dpi=150)

for item in summary:
    print(item)
print("saved", EVIDENCE / "load-chart.png")
