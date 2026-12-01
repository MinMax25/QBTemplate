"""翻訳リソースの検査と、言語パックの作業支援を行う。

使い方(リポジトリのどのフォルダからでも実行できる):
    python tools/localization/localization.py check
        内蔵の英語と日本語で、キーとプレースホルダーが一致することを確認する
    python tools/localization/localization.py check --packs [--require-complete]
        言語パックも確認する。不足キーは報告だけで、--require-complete を指定すると不一致とする
    python tools/localization/localization.py candidates
        画面やコードに直接書かれた文字列の候補を報告する(判定はしない)
    python tools/localization/localization.py add-missing <カルチャ> [--dry-run]
        言語パックに不足しているキーを英語の文言で追加する。既存の訳は変更しない

終了コード: 0 成功、1 検査の不一致、2 入力の誤り。
標準ライブラリだけを使う。アプリのビルドと実行には使わない。
"""

import argparse
import os
import pathlib
import re
import sys
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape

# 左から順に、エスケープした波括弧、書式項目、単独の波括弧(不正)を取り出す
BRACE_TOKEN = re.compile(r"\{\{|\}\}|\{(\d+)(?:,[^{}]*)?(?::[^{}]*)?\}|[{}]")
CULTURE = re.compile(r"[A-Za-z]{2,3}(?:-[A-Za-z0-9]{2,8})*")
AXAML_TEXT = re.compile(
    r"\b(Text|Header|Content|Title|PlaceholderText|Watermark|ToolTip\.Tip|AutomationProperties\.Name)\s*=\s*\"([^\"{][^\"]*)\""
)
CODE_TEXT = re.compile(r"\b(Text|Header|Content|Title|Message|Label|DisplayName)\s*=\s*\$?\"([^\"]*[^\W\d_][^\"]*)\"")


class InputError(Exception):
    pass


def find_project(root):
    found = sorted(root.glob("*/Properties/Resources.resx"))
    if len(found) != 1:
        raise InputError(f"{root} の直下のプロジェクトに Properties/Resources.resx が1つだけ必要です(検出 {len(found)} 件)。")
    return found[0].parent.parent


def load_resx(path):
    """(キーの辞書, 重複したキー) を返す。"""
    if not path.is_file():
        raise InputError(f"ファイルがありません: {path}")
    data = path.read_bytes()
    if b"<!DOCTYPE" in data:
        raise InputError(f"{path.name}: DTDは使用できません。")
    try:
        document = ET.fromstring(data)
    except ET.ParseError as error:
        raise InputError(f"{path}: XMLとして読めません: {error}") from error
    if document.tag != "root":
        raise InputError(f"{path}: ルート要素が root ではありません。")
    values, duplicates = {}, []
    for element in document.findall("data"):
        name, value = element.get("name"), element.find("value")
        if not name or value is None:
            raise InputError(f"{path}: name と value のない data があります。")
        if name in values:
            duplicates.append(name)
        values[name] = value.text or ""
    return values, duplicates


def placeholders(text):
    """書式項目の番号の集合を返す。波括弧が書式として不正なら None。"""
    numbers = set()
    for match in BRACE_TOKEN.finditer(text):
        if match.group(1) is not None:
            numbers.add(int(match.group(1)))
        elif len(match.group(0)) == 1:
            return None
    return numbers


def check_base(label, base):
    """基準にする英語の値を確認し、不一致の一覧を返す。"""
    problems = []
    for name, value in base.items():
        if not value.strip():
            problems.append(f"{label}: 値が空です: {name}")
        elif placeholders(value) is None:
            problems.append(f"{label}: 書式が不正です(波括弧): {name}")
    return problems


def compare(label, base, target, duplicates, require_complete):
    """base(英語)を基準に target を確認し、(不一致の一覧, 不足キー) を返す。"""
    problems = [f"{label}: キーが重複しています: {name}" for name in duplicates]
    missing = [name for name in base if name not in target]
    obsolete = [name for name in target if name not in base]
    problems += [f"{label}: 英語にないキーです: {name}" for name in obsolete]
    if require_complete:
        problems += [f"{label}: キーがありません: {name}" for name in missing]
    for name, value in target.items():
        if name not in base:
            continue
        if not value.strip():
            problems.append(f"{label}: 値が空です: {name}")
            continue
        actual = placeholders(value)
        if actual is None:
            problems.append(f"{label}: 書式が不正です(波括弧): {name}")
            continue
        # 英語が不正な場合は英語側の不一致として報告するため、番号は比較しない
        expected = placeholders(base[name])
        if expected is not None and actual != expected:
            problems.append(
                f"{label}: プレースホルダーが一致しません: {name} (英語 {sorted(expected)}、対象 {sorted(actual)})"
            )
    return problems, missing


def pack_files(project):
    return sorted((project / "LanguagePacks").glob("*/*.resx"))


def check(root, include_packs, require_complete):
    project = find_project(root)
    base, base_duplicates = load_resx(project / "Properties" / "Resources.resx")
    problems = [f"Resources.resx: キーが重複しています: {name}" for name in base_duplicates]
    problems += check_base("Resources.resx", base)
    japanese, duplicates = load_resx(project / "Properties" / "Resources.ja.resx")
    # 内蔵の日本語は常に全キーを必要とする
    found, _ = compare("Resources.ja.resx", base, japanese, duplicates, True)
    problems += found
    print(f"内蔵: 英語 {len(base)} キー、日本語 {len(japanese)} キー")

    if include_packs:
        files = pack_files(project)
        if not files:
            raise InputError("言語パックがありません: LanguagePacks/<カルチャ>/*.resx")
        for path in files:
            values, duplicates = load_resx(path)
            code = path.parent.name
            found, missing = compare(code, base, values, duplicates, require_complete)
            problems += found
            print(f"{code}: {len(values)} キー、不足 {len(missing)}")

    for problem in problems:
        print(problem, file=sys.stderr)
    if problems:
        print(f"不一致 {len(problems)} 件", file=sys.stderr)
        return 1
    print("キーとプレースホルダーの不一致はありません。")
    return 0


def candidates(root):
    project = find_project(root)
    count = 0
    for path in sorted(project.rglob("*")):
        relative = path.relative_to(project)
        if relative.parts[0] in ("bin", "obj", "Properties") or path.name.endswith(".g.cs"):
            continue
        pattern = AXAML_TEXT if path.suffix == ".axaml" else CODE_TEXT if path.suffix == ".cs" else None
        if pattern is None:
            continue
        for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), start=1):
            if line.lstrip().startswith(("//", "<!--")):
                continue
            for match in pattern.finditer(line):
                if not any(c.isalpha() for c in match.group(2)):
                    continue
                print(f"{relative.as_posix()}:{number}: {match.group(1)} = {match.group(2)!r}")
                count += 1
    print(f"候補 {count} 件(サンプルデータや部品名など、翻訳が不要なものを含みます。網羅は保証しません)。")
    return 0


def add_missing(root, culture, dry_run):
    if not CULTURE.fullmatch(culture) or culture.lower() in ("en-us", "ja-jp"):
        raise InputError(f"言語パックに使えないカルチャです: {culture}")
    project = find_project(root)
    base, _ = load_resx(project / "Properties" / "Resources.resx")
    folder = project / "LanguagePacks" / culture
    existing = sorted(folder.glob("*.resx")) if folder.is_dir() else []

    defined = set()
    for path in existing:
        defined.update(load_resx(path)[0])
    missing = [name for name in base if name not in defined]
    for name in sorted(defined - set(base)):
        print(f"{culture}: 英語にないキーです(削除はしません): {name}")
    if not missing:
        print(f"{culture}: 不足しているキーはありません。")
        return 0

    target = folder / f"{project.name}.Resources.resx"
    for name in missing:
        print(f"{culture}: 追加{'予定' if dry_run else ''}: {name}")
    if dry_run:
        print(f"不足 {len(missing)} 件(書き込みなし)。")
        return 0

    if target.is_file():
        original = target.read_bytes()
    else:
        original = b'<?xml version="1.0" encoding="utf-8"?>\r\n<root>\r\n</root>\r\n'
    end = original.rfind(b"</root>")
    if end < 0:
        raise InputError(f"{target}: </root> がありません。")
    newline = "\r\n" if b"\r\n" in original else "\n"
    block = "".join(
        f'  <data name="{escape(name, {chr(34): "&quot;"})}" xml:space="preserve">\n    <value>{escape(base[name])}</value>\n  </data>\n'
        for name in missing
    ).replace("\n", newline)
    # 既存の内容はそのまま残し、終了タグの前へ追加する
    updated = original[:end] + block.encode("utf-8") + original[end:]

    folder.mkdir(parents=True, exist_ok=True)
    temporary = target.with_name(f"{target.name}.{os.getpid()}.tmp")
    try:
        with temporary.open("xb") as stream:
            stream.write(updated)
        load_resx(temporary)
        os.replace(temporary, target)
    finally:
        temporary.unlink(missing_ok=True)
    print(f"{target.relative_to(root).as_posix()} に英語の文言で {len(missing)} 件追加しました。翻訳してください。")
    return 0


def main(argv=None):
    parser = argparse.ArgumentParser(description="翻訳リソースの検査と作業支援。")
    parser.add_argument(
        "--root",
        type=pathlib.Path,
        default=pathlib.Path(__file__).resolve().parents[2],
        help="リポジトリのルート(既定はこのスクリプトから2つ上のフォルダ)",
    )
    commands = parser.add_subparsers(dest="command", required=True)
    check_parser = commands.add_parser("check", help="キーとプレースホルダーを検査する")
    check_parser.add_argument("--packs", action="store_true", help="言語パックも検査する")
    check_parser.add_argument("--require-complete", action="store_true", help="言語パックの不足キーも不一致とする")
    commands.add_parser("candidates", help="直接書かれた文字列の候補を報告する")
    add_parser = commands.add_parser("add-missing", help="言語パックに不足キーを追加する")
    add_parser.add_argument("culture")
    add_parser.add_argument("--dry-run", action="store_true", help="書き込まずに不足を表示する")
    options = parser.parse_args(argv)
    try:
        root = options.root.resolve()
        if options.command == "check":
            if options.require_complete and not options.packs:
                raise InputError("--require-complete は --packs と一緒に指定してください。")
            return check(root, options.packs, options.require_complete)
        if options.command == "candidates":
            return candidates(root)
        return add_missing(root, options.culture, options.dry_run)
    except (InputError, OSError, UnicodeDecodeError) as error:
        print(error, file=sys.stderr)
        return 2


if __name__ == "__main__":
    if hasattr(sys.stderr, "reconfigure"):
        sys.stdout.reconfigure(errors="replace")
        sys.stderr.reconfigure(errors="replace")
    sys.exit(main())
