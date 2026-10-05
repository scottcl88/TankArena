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
from verify_angle_source_review import verify as angle_source_verify, legal_comments
from verify_angle_advisory_review import verify as angle_advisory_verify
import hashlib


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

    def test_nonleading_parser_exception_retained(self):
        fixture = (b"// Copyright original author\nint own_code;\n"
                   b"/* Copyright generator author */\nint generated_code;\n"
                   b"/* As a special exception, larger works have separate terms. */")
        comments = legal_comments(fixture)
        self.assertEqual(3, len(comments))
        self.assertTrue(comments[-1]["text"].startswith("/* As a special exception"))
        self.assertNotIn("int own_code", "".join(x["text"] for x in comments))

    def test_angle_compiled_attribution_missing_rejected(self):
        angle_source_verify(self.root)
        path = self.root / "packaging/engine-build/angle-source-attributions.json"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["translationUnits"][0]["legalComments"] = []
        payload = json.dumps(data).encode("utf-8")
        path.write_bytes(payload)
        manifest_path = self.root / "packaging/engine-build/angle-review.json"
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        manifest["sourceReview"]["sha256"] = hashlib.sha256(payload).hexdigest()
        manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "compiled-file attribution"):
            angle_source_verify(self.root)

    def test_angle_advisory_count_change_rejected(self):
        angle_advisory_verify(self.root)
        path = self.root / "packaging/engine-build/angle-review.json"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["advisoryReview"]["auditFindings"] -= 1
        path.write_text(json.dumps(data), encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "Advisory count differs"):
            angle_advisory_verify(self.root)

    def test_changed_attribution_rejected(self):
        accesskit_verify(self.root)
        path = self.root / "packaging/engine-build/accesskit-attributions.json"
        path.write_bytes(path.read_bytes() + b" ")
        with self.assertRaisesRegex(ValueError, "hash mismatch"):
            accesskit_verify(self.root)

    def change_fix_review(self, change):
        path = self.root / "packaging/engine-build/angle-fix-review.json"
        data = json.loads(path.read_bytes())
        change(data)
        payload = json.dumps(data).encode("utf-8")
        path.write_bytes(payload)
        manifest_path = self.root / "packaging/engine-build/angle-review.json"
        manifest = json.loads(manifest_path.read_bytes())
        manifest["fixReview"]["sha256"] = hashlib.sha256(payload).hexdigest()
        manifest_path.write_text(json.dumps(manifest), encoding="utf-8")

    def test_fix_clearance_claim_rejected(self):
        angle_advisory_verify(self.root)
        self.change_fix_review(lambda data: data["mappings"][0].update(status="cleared"))
        with self.assertRaisesRegex(ValueError, "must remain open"):
            angle_advisory_verify(self.root)

    def test_fix_member_exclusion_claim_rejected(self):
        self.change_fix_review(lambda data: data["mappings"][0]["sourceObservations"][0].update(suppliedMember=None))
        with self.assertRaisesRegex(ValueError, "supplied member differs"):
            angle_advisory_verify(self.root)

    def test_fix_cve_association_rejected(self):
        self.change_fix_review(lambda data: data["mappings"][0].update(id="CVE-2099-0001"))
        with self.assertRaisesRegex(ValueError, "CVE association differs"):
            angle_advisory_verify(self.root)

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
