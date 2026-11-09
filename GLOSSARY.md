# crap4dotnet

Scores C# members by cyclomatic complexity, cognitive complexity and test coverage, so people and agents can see which code is both complex and under-tested.

## Language

**Member**:
A method, constructor, local function or branching property accessor that receives its own score.
_Avoid_: Function, method (when the scope is wider than methods)

**Report entry**:
One scored row for one member, identified by namespace, type name and member name. Overloads are separate entries with the same label.
_Avoid_: Result, line

**CRAP score**:
The risk of a member, from its cyclomatic complexity and its coverage. A member with no coverage data has no CRAP score.
_Avoid_: CRAP value, risk

**Gate**:
An opt-in check that fails the run when a score is above a limit. The tool has one gate per score: cognitive complexity and CRAP.
_Avoid_: Threshold check, quality check

**Offender**:
A report entry that breaks a gate. For the CRAP gate with a baseline, an entry also needs to be new or worse than in the baseline. Each offender is named on stderr with its file and line.
_Avoid_: Violation, failure

**Baseline**:
An earlier `crap.json` that a run is compared with. Entries are compared per identity key by their worst CRAP score. A run fails only when an entry is worse than in the baseline and above the CRAP limit.
_Avoid_: Snapshot, reference report
