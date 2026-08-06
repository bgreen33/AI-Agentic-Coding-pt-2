// The saved pre-fight state of the dragon encounter (see CONTEXT.md / ADR-0004):
// a deep-copied snapshot of the fully-shopped player plus the dragon's full,
// rolled HealthPoints, captured once the moment combat begins. On defeat the
// player can retry from it — Restore heals the same dragon back to full and hands
// back a pristine copy of the character. Pure of console I/O, like Combat's
// testable pieces, so capture-and-restore is unit-tested through this interface.
public class Checkpoint
{
    private readonly Player _snapshot;
    private readonly int _dragonHealth;

    // Captures at combat entry. The player is deep-cloned so the snapshot is
    // decoupled from the live character (which fights on and is mutated); the
    // dragon's HealthPoints is recorded as a plain int, so no Dragon reference is
    // held and no new Dragon seam is introduced.
    public Checkpoint(Player player, Dragon dragon)
    {
        _snapshot = player.Clone();
        _dragonHealth = dragon.HealthPoints;
    }

    // Restores the fight to how it began: heals the given dragon back to its
    // captured HealthPoints and returns a fresh clone of the snapshot. Cloning on
    // every call keeps the snapshot pristine, so repeated retries each start from
    // an untouched copy — no attempt can corrupt the checkpoint.
    public Player Restore(Dragon dragon)
    {
        dragon.HealthPoints = _dragonHealth;
        return _snapshot.Clone();
    }
}
