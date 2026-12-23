"""Lists code in Ronda that looks unused. Read-only: builds a copy in a temp folder.

Run from the repo root: python .claude/scripts/find_unused.py
Every line is a candidate, not proof. See .claude/agents/code-cleaner.md.
"""
import collections
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile

RULES = "IDE0005|IDE0044|IDE0051|IDE0052|IDE0059|IDE0060|CA1823|CS0\\d{3}"
DECLARATION = re.compile(
    r"^[ \t]*(?:public|internal|protected|private)\s[^=;(){]*?\b(\w+)\s*(?:<[^>]*>)?\s*(?:\(|\{|=|;|$)", re.M)


def start_build(copy):
    skip = shutil.ignore_patterns("bin", "obj")
    for name in ("Ronda.slnx", "Directory.Build.props", ".editorconfig"):
        shutil.copy(name, copy)
    for name in ("src", "tests"):
        shutil.copytree(name, copy / name, ignore=skip)
    return subprocess.Popen(
        ["dotnet", "build", "Ronda.slnx", "--no-incremental", "-v", "q",
         "-p:EnforceCodeStyleInBuild=true", "-p:AnalysisLevelStyle=latest-all",
         "-p:GenerateDocumentationFile=true", "-p:TreatWarningsAsErrors=false"],
        cwd=copy, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")


def read(*patterns):
    listed = subprocess.run(["git", "ls-files", "-co", "--exclude-standard", *patterns],
                            capture_output=True, text=True, check=True).stdout.splitlines()
    return {f: pathlib.Path(f).read_text(encoding="utf-8-sig") for f in listed if pathlib.Path(f).exists()}


def words(files):
    return collections.Counter(w for text in files.values() for w in re.findall(r"\w+", text))


def print_named_once():
    source = read("src/*.cs", "src/*.axaml")
    in_source, in_tests = words(source), words(read("tests/*.cs"))
    print("== Members named only once in src (tests: how often the tests name them)")
    for file, text in source.items():
        if not file.endswith(".cs"):
            continue
        for match in DECLARATION.finditer(text):
            name = match[1]
            generated = in_source[name + "Command"] or in_source[name.removesuffix("Async") + "Command"]
            if in_source[name] == 1 and not generated and not name.endswith("Extensions"):
                line = text.count("\n", 0, match.start(1)) + 1
                print(f"{file}:{line} {name} (tests: {in_tests[name]})")


def main():
    with tempfile.TemporaryDirectory(prefix="ronda-unused-", ignore_cleanup_errors=True) as folder:
        build = start_build(pathlib.Path(folder))
        print_named_once()
        log = build.communicate()[0]
    print("\n== Compiler and analyzer")
    found = re.findall(rf"((?:src|tests)[^\n]*?\(\d+,\d+\)): \w+ ({RULES}): ([^\n]*?)(?: \(https|\s*\[|\n)", log)
    for where, rule, message in sorted(set(found)):
        print(f"{where} {rule} {message}")
    if build.returncode:
        print("The build failed, so this list is incomplete:")
        print("\n".join(line for line in log.splitlines() if ": error " in line)[:3000])
        sys.exit(1)


main()
