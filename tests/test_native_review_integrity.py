"""Owned negative fixtures for native review evidence; no upstream code execution."""
import json
from pathlib import Path
import shutil
import tempfile
import unittest

from compare_rust_archive_objects import compare, members
from verify_accesskit_review import verify as accesskit_verify
from verify_rust_runtime_review import verify as rust_verify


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


if __name__ == "__main__":
    unittest.main()
