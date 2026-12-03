from pathlib import Path
r=Path(__file__).resolve().parents[1]
source=(r/'tests/phase4u_browser_test.py').read_text(encoding='utf-8-sig')
source=source.replace("'3.3.3'","'3.3.4'").replace('version 3.3.3','version 3.3.4').replace('WorkJournal.LocalGuest.333','WorkJournal.LocalGuest.334')
source=source.replace('artifacts/phase4u-browser.json','artifacts/phase4v-legacy-u-browser.json').replace('artifacts/phase4u-legacy-browser.json','artifacts/phase4v-legacy-t-browser.json')
exec(compile(source,str(r/'tests/phase4u_browser_test.py'),'exec'))
