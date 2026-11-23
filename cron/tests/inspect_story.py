import csv, sys

story_ids = sys.argv[1:] if len(sys.argv) > 1 else ["IW8-266"]
with open("docs/backlog/IndiaWorks_Master_Backlog.csv", encoding="utf-8-sig") as f:
    r = csv.DictReader(f)
    for row in r:
        if row["Story ID"] in story_ids:
            print(f"=== {row['Story ID']} ({row['Priority']}): {row['Title']} ===")
            print(f"Dependencies: {row['Dependencies']}")
            print(f"Status: {row['Status']}")
            print(f"Scope Summary:\n{row['Scope Summary']}")
            print(f"Acceptance Criteria:\n{row['Acceptance Criteria']}")
            print("-" * 60)
