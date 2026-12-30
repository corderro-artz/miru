import unittest

from version import validate


class VersionTests(unittest.TestCase):
    def test_allowed_versions(self):
        for version in ("0.0.0-alpha", "0.1.0-alpha", "1.2.3-beta", "1.2.3"):
            with self.subTest(version=version):
                validate(version, "v" + version)

    def test_rejects_unsupported_versions(self):
        for version in ("1.2.3-beta.2", "1.2.3-alpha.2", "1.2.3-rc", "1.2.3.4",
                        "01.2.3", "1.02.3", "1.2.03", "1.2", "1.2.3+build", "1.2.3-beta\n"):
            with self.subTest(version=version), self.assertRaises(ValueError):
                validate(version)

    def test_tag_must_match_project(self):
        for tag in ("1.2.3-beta", "v1.2.3", "v1.2.3-alpha", "v1.2.3-beta.2", "v1.2.3-beta\n"):
            with self.subTest(tag=tag), self.assertRaises(ValueError):
                validate("1.2.3-beta", tag)

    def test_versions_advance_in_semver_order(self):
        validate("0.10.0-alpha", previous="0.9.0-alpha")
        validate("1.0.0-beta", previous="1.0.0-alpha")
        validate("1.0.0", previous="1.0.0-beta")
        for version in ("1.0.0-beta", "1.0.0-alpha", "0.9.9"):
            with self.subTest(version=version), self.assertRaises(ValueError):
                validate(version, previous="1.0.0-beta")
