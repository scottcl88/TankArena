"""Owned negative fixtures for native review evidence; no upstream code execution."""
import json
from pathlib import Path
import shutil
import io
import tarfile
import tempfile
import unittest

from compare_rust_archive_objects import compare, members
from verify_accesskit_review import verify as accesskit_verify
from verify_rust_runtime_review import verify as rust_verify
from verify_accesskit_build_inputs import check_members, isolated
from verify_angle_review import verify as angle_verify


class NativeReviewIntegrity(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.root = Path(self.folder.name)
        source = Path(__file__).resolve().parents[1] / "packaging/engine-build"
        shutil.copytree(source, self.root / "packaging/engine-build")

    def test_changed_rust_notice_rejected(self):
        rust_verify(self.root)
        path = self.root / "packaging/engine-build/rust-notices/LICENSE-MIT"
        path.write_bytes(path.read_bytes() + b"altered")
        with self.assertRaisesRegex(ValueError, "hash mismatch"):
            rust_verify(self.root)

    def test_changed_angle_notice_rejected(self):
        angle_verify(self.root)
        path = self.root / "packaging/engine-build/angle-notices/CHROMIUM-BSD.txt"
        path.write_bytes(path.read_bytes() + b"altered")
        with self.assertRaisesRegex(ValueError, "hash mismatch"):
            angle_verify(self.root)

    def test_angle_notice_association_missing_rejected(self):
        path = self.root / "packaging/engine-build/angle-review.json"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["components"][2]["notices"] = ["absent.txt"]
        path.write_text(json.dumps(data), encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "Missing component notice"):
            angle_verify(self.root)

    def test_angle_source_coverage_missing_rejected(self):
        path = self.root / "packaging/engine-build/angle-review.json"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["selectedZlibSources"].pop()
        path.write_text(json.dumps(data), encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "coverage differs"):
            angle_verify(self.root)

    def test_changed_attribution_rejected(self):
        accesskit_verify(self.root)
        path = self.root / "packaging/engine-build/accesskit-attributions.json"
        path.write_bytes(path.read_bytes() + b" ")
        with self.assertRaisesRegex(ValueError, "hash mismatch"):
            accesskit_verify(self.root)

    def test_notice_association_missing_rejected(self):
        path = self.root / "packaging/engine-build/accesskit-review.json"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["components"][0]["notices"] = ["absent.txt"]
        path.write_text(json.dumps(data), encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "Missing component notice"):
            accesskit_verify(self.root)

    def test_truncated_archive_rejected(self):
        with self.assertRaisesRegex(ValueError, "Truncated archive header"):
            list(members(b"!<arch>\npartial"))

    def test_no_runtime_objects_rejected(self):
        library = self.root / "empty.lib"
        library.write_bytes(b"!<arch>\n")
        with self.assertRaisesRegex(ValueError, "No matching compiler-builtins"):
            compare(library, self.root)

    def test_build_input_outside_workspace_rejected(self):
        with self.assertRaisesRegex(ValueError, "escapes ignored workspace"):
            isolated(self.root, "../other-project")

    def test_changed_extracted_build_source_rejected(self):
        archive = self.root / "source.tar.gz"
        folder = self.root / "source"
        folder.mkdir()
        with tarfile.open(archive, "w:gz") as contents:
            item = tarfile.TarInfo("publisher/source.rs")
            item.size = len(b"original")
            contents.addfile(item, io.BytesIO(b"original"))
        path = folder / "source.rs"
        path.write_bytes(b"original")
        check_members(archive, folder, exclude=("target",))
        path.write_bytes(b"changed")
        with self.assertRaisesRegex(ValueError, "input mismatch"):
            check_members(archive, folder, exclude=("target",))
        path.write_bytes(b"original")
        (folder / "build.rs").write_bytes(b"unreviewed build script")
        with self.assertRaisesRegex(ValueError, "Unreviewed extracted source"):
            check_members(archive, folder, exclude=("target",))


if __name__ == "__main__":
    unittest.main()
