using Canyon;

int failures = 0;
void Check(string name, bool result) { if (!result) { Console.Error.WriteLine("FAIL: " + name); failures++; } }
bool Near(float x, float y) => Math.Abs(x - y) < .001f;
var config = new ControlPointConfig { captureSeconds = 2, scoreToWin = 10, scorePerSecond = 1 };
var p = new ControlPoint(config);
p.Step(1, 1, 0);
Check("partial capture", p.Owner == -1 && p.CapturingTeam == 0 && Near(p.Progress, .5f));
p.Step(3, 1, 1);
Check("contested freezes capture and scoring", p.Contested && Near(p.Progress, .5f) && Near(p.Score(0), 0));
p.Step(2, 1, 0);
Check("capture and remaining time scored", p.Owner == 0 && Near(p.Score(0), 1));
p.Step(1, 0, 0);
Check("empty point held by owner", Near(p.Score(0), 2));
p.Step(1, 0, 1);
Check("owner scores during opposing capture", Near(p.Score(0), 3) && Near(p.Progress, .5f));
p.Step(1, 1, 0);
Check("owner defends and resets capture", p.CapturingTeam == -1 && Near(p.Progress, 0));
p.Step(3, 0, 1);
Check("capture switches and score split", p.Owner == 1 && Near(p.Score(0), 6) && Near(p.Score(1), 1));
p.Step(20, 0, 1);
Check("score capped and winner declared", p.Winner == 1 && Near(p.Score(1), 10));
p.Step(2, 1, 0);
Check("winner freezes state", p.Winner == 1 && p.Owner == 1 && Near(p.Score(0), 6));
var invalid = new ControlPointConfig { captureSeconds = 0 };
try { _ = new ControlPoint(invalid); Check("invalid configuration rejected", false); } catch (ArgumentOutOfRangeException) { }
var reversal = new ControlPoint(config);
reversal.Step(1, 1, 0); reversal.Step(1, 0, 1);
Check("switching attackers restarts capture", reversal.CapturingTeam == 1 && Near(reversal.Progress, .5f));
if (failures != 0) return 1;
Console.WriteLine("Control point rules passed.");
return 0;
