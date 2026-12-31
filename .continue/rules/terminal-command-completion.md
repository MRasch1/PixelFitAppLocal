---
alwaysApply: true
---

Use concise, shell-friendly syntax with proper spacing and quoting to enable better auto-completion in the terminal. Prefer single words or short phrases for commands that can be easily tab-completed (e.g., `ls -l` instead of `list-files --long-format`). Use forward slashes `/` for paths when possible rather than backslashes, and quote strings with single quotes `'` to avoid shell expansion issues.</parameter>
<parameter=description>
Applies when typing commands in the terminal/shell context. Helps AI generate command-line friendly syntax that works well with tab completion and shell parsing.</parameter>
<parameter=globs>
["**/*.{sh,py,json,yaml}"]