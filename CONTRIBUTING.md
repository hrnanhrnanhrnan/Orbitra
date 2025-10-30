Thank you for considering a contribution! By participating, you agree to follow the guidelines below and must acknowledge the [Contributor License Agreement (CLA)](./CLA.md) by including the statement “I have read and agree to the Orbitra CLA in CLA.md” in your pull request description or as a PR comment before it is merged.

### Ways to contribute
- Report bugs and performance issues
- Propose features or improvements
- Improve documentation and examples
- Triage issues and review PRs

### Development workflow (suggested)

```bash
# 1) Fork & clone
git clone https://github.com/hrnanhrnanhrnan/Orbitra.git
cd Orbitra

# 2) Create a branch
git switch -c feat/<short-topic>

# 3) Build & test
dotnet build -c Release
dotnet test -c Release

# 4) Format
dotnet format

# 5) Commit with a clear message
git commit -m "feat: add <thing> with tests"

# 6) Push and open a PR to the main repo
git push -u origin feat/<short-topic>
```

### Coding standards
- Prefer clear, allocation-aware code paths
- Avoid premature micro-optimizations unless measured
- Add or update tests for any behavior changes
- Keep public APIs minimal and DI-agnostic in [`Orbitra.Core`](src/Orbitra/Core)
- Follow existing naming and file structure

### Pull request checklist
- [ ] All tests pass locally
- [ ] New/changed behavior is covered by tests
- [ ] Public API changes documented
- [ ] Benchmarks (when relevant) included or referenced
- [ ] [CLA](./CLA.md) is acknowledged by including  
      “I have read and agree to the Orbitra CLA in CLA.md” in the PR description or a comment
