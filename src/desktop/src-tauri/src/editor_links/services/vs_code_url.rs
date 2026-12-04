use crate::engine_protocol::{EngineActionError, OperationErrorType};

const HEX_DIGITS: &[u8; 16] = b"0123456789ABCDEF";
const VS_CODE_FILE_URL_PREFIX: &str = "vscode://file";

enum ParsedRepositoryPath<'a> {
    Posix(Vec<&'a str>),
    Windows {
        drive_prefix: &'a str,
        segments: Vec<&'a str>,
    },
}

/// Validates inputs and builds a percent-encoded `vscode://file/<absolute-path>:<line>` URI.
pub fn build_vs_code_file_url(
    repository_path: &str,
    relative_path: &str,
    line: u32,
) -> Result<String, EngineActionError> {
    if line < 1 {
        return Err(validation_error(
            "editorLink.invalidLine",
            "The line number must be at least 1.",
        ));
    }

    let parsed_repo = parse_repository_path(repository_path)?;
    let relative_segments = parse_relative_path(relative_path)?;

    let mut url = String::from(VS_CODE_FILE_URL_PREFIX);

    let repo_segments = match parsed_repo {
        ParsedRepositoryPath::Posix(segments) => segments,
        ParsedRepositoryPath::Windows {
            drive_prefix,
            segments,
        } => {
            url.push('/');
            url.push_str(drive_prefix);
            segments
        }
    };

    for segment in repo_segments.into_iter().chain(relative_segments) {
        url.push('/');
        percent_encode_segment(segment, &mut url);
    }

    url.push(':');
    url.push_str(&line.to_string());

    Ok(url)
}

fn parse_repository_path(
    repository_path: &str,
) -> Result<ParsedRepositoryPath<'_>, EngineActionError> {
    if repository_path.trim().is_empty() {
        return Err(validation_error(
            "editorLink.invalidRepositoryPath",
            "The repository path must not be blank.",
        ));
    }

    if repository_path.chars().any(char::is_control) {
        return Err(validation_error(
            "editorLink.invalidRepositoryPath",
            "The repository path must not contain control characters.",
        ));
    }

    if repository_path.starts_with('/') {
        if repository_path.starts_with("//") {
            return Err(validation_error(
                "editorLink.invalidRepositoryPath",
                "The repository path must be a local absolute path.",
            ));
        }

        let trimmed = repository_path.trim_end_matches('/');
        let segments = if let Some(rest) = trimmed.strip_prefix('/') {
            collect_validated_segments(
                rest,
                &['/'],
                "editorLink.invalidRepositoryPath",
                "The repository path must not contain empty, current-directory, or parent-traversal segments.",
            )?
        } else {
            Vec::new()
        };

        return Ok(ParsedRepositoryPath::Posix(segments));
    }

    if has_windows_drive_absolute_prefix(repository_path) {
        let (drive_prefix, remainder) = repository_path.split_at(2);
        let trimmed = remainder.trim_end_matches(['/', '\\']);
        let segments = if let Some(rest) = trimmed.strip_prefix(['/', '\\']) {
            collect_validated_segments(
                rest,
                &['/', '\\'],
                "editorLink.invalidRepositoryPath",
                "The repository path must not contain empty, current-directory, or parent-traversal segments.",
            )?
        } else {
            Vec::new()
        };

        return Ok(ParsedRepositoryPath::Windows {
            drive_prefix,
            segments,
        });
    }

    Err(validation_error(
        "editorLink.invalidRepositoryPath",
        "The repository path must be an absolute path.",
    ))
}

fn parse_relative_path(relative_path: &str) -> Result<Vec<&str>, EngineActionError> {
    if relative_path.trim().is_empty() {
        return Err(validation_error(
            "editorLink.invalidPath",
            "The file path must not be blank.",
        ));
    }

    if relative_path.chars().any(char::is_control) {
        return Err(validation_error(
            "editorLink.invalidPath",
            "The file path must not contain control characters.",
        ));
    }

    if relative_path.starts_with(['/', '\\']) || has_windows_drive_prefix(relative_path) {
        return Err(validation_error(
            "editorLink.invalidPath",
            "The file path must be relative to the repository.",
        ));
    }

    collect_validated_segments(
        relative_path,
        &['/', '\\'],
        "editorLink.invalidPath",
        "The file path must not contain empty, current-directory, or parent-traversal segments.",
    )
}

fn collect_validated_segments<'a>(
    input: &'a str,
    separators: &[char],
    code: &'static str,
    message: &'static str,
) -> Result<Vec<&'a str>, EngineActionError> {
    let mut segments = Vec::new();

    for segment in input.split(separators) {
        if segment.is_empty() || matches!(segment.trim(), "." | "..") {
            return Err(validation_error(code, message));
        }
        segments.push(segment);
    }

    Ok(segments)
}

fn has_windows_drive_prefix(path: &str) -> bool {
    let bytes = path.as_bytes();
    bytes.len() >= 2 && bytes[0].is_ascii_alphabetic() && bytes[1] == b':'
}

fn has_windows_drive_absolute_prefix(path: &str) -> bool {
    has_windows_drive_prefix(path) && matches!(path.as_bytes().get(2), Some(b'/' | b'\\'))
}

fn percent_encode_segment(segment: &str, out: &mut String) {
    for &byte in segment.as_bytes() {
        if matches!(
            byte,
            b'A'..=b'Z' | b'a'..=b'z' | b'0'..=b'9' | b'-' | b'.' | b'_' | b'~'
        ) {
            out.push(byte as char);
        } else {
            out.push('%');
            out.push(HEX_DIGITS[(byte >> 4) as usize] as char);
            out.push(HEX_DIGITS[(byte & 0x0F) as usize] as char);
        }
    }
}

fn validation_error(code: &'static str, message: &'static str) -> EngineActionError {
    EngineActionError::transport(None, code, OperationErrorType::Validation, message)
}

#[cfg(test)]
mod tests {
    use super::build_vs_code_file_url;
    use crate::engine_protocol::{ActionErrorKind, OperationErrorType};

    #[test]
    fn builds_posix_vs_code_url_and_encodes_reserved_and_non_ascii_bytes() {
        assert_eq!(
            build_vs_code_file_url("/Users/dev/My Repo", "src/a b.ts", 42)
                .expect("valid POSIX path should build a URL"),
            "vscode://file/Users/dev/My%20Repo/src/a%20b.ts:42"
        );

        assert_eq!(
            build_vs_code_file_url("/Users/dev/My Repo/", "src/a#b?c%d:e~1_2.rs", 1)
                .expect("trailing slash and special characters should encode safely"),
            "vscode://file/Users/dev/My%20Repo/src/a%23b%3Fc%25d%3Ae~1_2.rs:1"
        );

        assert_eq!(
            build_vs_code_file_url("/tmp/Проекти/café", "src/файл.ts", 9)
                .expect("non-ASCII UTF-8 segments should percent-encode every byte"),
            "vscode://file/tmp/%D0%9F%D1%80%D0%BE%D0%B5%D0%BA%D1%82%D0%B8/caf%C3%A9/src/%D1%84%D0%B0%D0%B9%D0%BB.ts:9"
        );
    }

    #[test]
    fn builds_windows_drive_vs_code_url_with_backslashes_or_forward_slashes() {
        assert_eq!(
            build_vs_code_file_url(r"C:\Users\My Repo", "src/App.tsx", 12)
                .expect("Windows backslash path should build a URL"),
            "vscode://file/C:/Users/My%20Repo/src/App.tsx:12"
        );

        assert_eq!(
            build_vs_code_file_url("D:/Work/My Repo/", r"src\nested\file name.rs", 7)
                .expect("Windows forward-slash path should build a URL"),
            "vscode://file/D:/Work/My%20Repo/src/nested/file%20name.rs:7"
        );
    }

    #[test]
    fn rejects_invalid_repository_paths() {
        for invalid_repo in [
            "",
            "   ",
            "repo",
            "./repo",
            "../repo",
            "C:repo",
            r"\\server\share\repo",
            "//server/share/repo",
            "/Users/dev\0/repo",
            "/Users/dev\n/repo",
            "/Users/dev\r/repo",
            "/Users/dev\x1b/repo",
            "/Users/../etc",
            "/Users/.. /etc",
            "/Users/./repo",
            "/Users//repo",
            r"C:\Users\..\repo",
        ] {
            let error = build_vs_code_file_url(invalid_repo, "src/lib.rs", 1).expect_err(&format!(
                "repository path `{invalid_repo}` should be rejected"
            ));
            assert_eq!(error.kind, ActionErrorKind::Transport);
            assert_eq!(error.errors.len(), 1);
            assert_eq!(error.errors[0].error_type, OperationErrorType::Validation);
            assert_eq!(error.errors[0].code, "editorLink.invalidRepositoryPath");
        }
    }

    #[test]
    fn rejects_invalid_relative_paths() {
        for invalid_path in [
            "",
            "   ",
            "/etc/passwd",
            r"\Windows\System32",
            "C:foo",
            r"C:\foo",
            "../a",
            "a/../b",
            r"a\..\b",
            "./a.rs",
            "a/./b.rs",
            "src//a.rs",
            "src/a.rs/",
            "src/\0a.rs",
            "src/\na.rs",
            "src/\ra.rs",
            "src/\x1ba.rs",
            "src/.. /a.rs",
        ] {
            let error = build_vs_code_file_url("/Users/dev/repo", invalid_path, 1).expect_err(
                &format!("relative path `{invalid_path}` should be rejected"),
            );
            assert_eq!(error.kind, ActionErrorKind::Transport);
            assert_eq!(error.errors.len(), 1);
            assert_eq!(error.errors[0].error_type, OperationErrorType::Validation);
            assert_eq!(error.errors[0].code, "editorLink.invalidPath");
        }
    }

    #[test]
    fn rejects_zero_line_number() {
        let error = build_vs_code_file_url("/Users/dev/repo", "src/lib.rs", 0)
            .expect_err("line 0 should be rejected");
        assert_eq!(error.kind, ActionErrorKind::Transport);
        assert_eq!(error.errors.len(), 1);
        assert_eq!(error.errors[0].error_type, OperationErrorType::Validation);
        assert_eq!(error.errors[0].code, "editorLink.invalidLine");
    }
}
