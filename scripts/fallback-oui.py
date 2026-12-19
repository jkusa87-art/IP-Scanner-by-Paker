"""Read only the OUI data entry from the previously verified portable release."""
import hashlib, json, pathlib, re, sys, zipfile
archive = pathlib.Path(sys.argv[1])
expected = '04e8d16021654fbaaaa375ab71fafe67164e424c9171d2e5bfa37cba5bc8bece'
assert hashlib.sha256(archive.read_bytes()).hexdigest() == expected, 'Unexpected source archive'
with zipfile.ZipFile(archive) as z:
    found = [i for i in z.infolist() if i.filename.replace('\\', '/').lower() == 'ipscanner/oui.txt']
    assert len(found) == 1 and 0 < found[0].file_size < 32 * 1024 * 1024, 'Missing/unexpected OUI data'
    data = z.read(found[0])
rows = data.decode('utf-8-sig').splitlines()
assert len(rows) >= 10000 and all(re.fullmatch(r'[0-9A-F]{6};.+', row) for row in rows), 'Invalid OUI data'
root = pathlib.Path(__file__).resolve().parent.parent / 'IPScanner'
(root / 'oui.txt').write_bytes(data)
(root / 'oui-source.json').write_text(json.dumps({'source': 'https://github.com/jkusa87-art/IP-Scanner-by-Paker/releases/tag/v0.3.4', 'fallback': True, 'sourceArchiveSha256': expected, 'dataSha256': hashlib.sha256(data).hexdigest(), 'records': len(rows), 'downloadedAt': None}, indent=2)+'\n', encoding='utf-8')
print(f'Using verified previous release OUI: {len(rows)} records')
