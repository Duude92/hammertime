using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Editing.History;
using Sledge.BspEditor.Modification;

namespace Sledge.BspEditor.Editing.Tests;

public class HistoryStackTests
{
    private sealed class StubOperation : IOperation
    {
        public bool Trivial => false;
        public Task<Change> Perform(MapDocument document) => Task.FromResult(new Change(document));
        public Task<Change> Reverse(MapDocument document) => Task.FromResult(new Change(document));
    }

    [Fact]
    public void AddUndoRedo_TracksPointerAndOperations()
    {
        var stack = new HistoryStack(10);
        var op1 = new StubOperation();
        var op2 = new StubOperation();

        Assert.False(stack.CanUndo());
        Assert.False(stack.CanRedo());
        Assert.Null(stack.UndoOperation());
        Assert.Null(stack.RedoOperation());

        stack.Add(op1);
        stack.Add(op2);

        Assert.True(stack.CanUndo());
        Assert.Same(op2, stack.UndoOperation());
        Assert.False(stack.CanRedo());
        Assert.Equal(2, stack.GetOperations().Count());

        stack.Remove(op2);
        Assert.Same(op1, stack.UndoOperation());
        Assert.True(stack.CanRedo());
        Assert.Same(op2, stack.RedoOperation());

        // Re-adding the current redo operation advances the pointer
        stack.Add(op2);
        Assert.Same(op2, stack.UndoOperation());
        Assert.False(stack.CanRedo());
    }

    [Fact]
    public void Add_AfterUndo_TruncatesRedoBranch()
    {
        var stack = new HistoryStack(10);
        var op1 = new StubOperation();
        var op2 = new StubOperation();
        var op3 = new StubOperation();

        stack.Add(op1);
        stack.Add(op2);
        stack.Remove(op2);
        stack.Add(op3);

        Assert.False(stack.CanRedo());
        Assert.Same(op3, stack.UndoOperation());
        Assert.Equal(new IOperation[] { op1, op3 }, stack.GetOperations());
    }

    [Fact]
    public void Add_ExceedingMaximumSize_EvictsOldestEntry()
    {
        var stack = new HistoryStack(2);
        var op1 = new StubOperation();
        var op2 = new StubOperation();
        var op3 = new StubOperation();

        stack.Add(op1);
        stack.Add(op2);
        stack.Add(op3);

        Assert.Equal(new IOperation[] { op2, op3 }, stack.GetOperations());
    }

    [Fact]
    public void Clear_And_Clone_ResetStack()
    {
        var stack = new HistoryStack(5);
        stack.Add(new StubOperation());

        var clone = Assert.IsType<HistoryStack>(stack.Clone());
        Assert.False(clone.CanUndo());
        Assert.False(stack.AffectsRendering);
        Assert.Equal("HistoryStack", stack.ToSerialisedObject().Name);

        stack.Clear();
        Assert.False(stack.CanUndo());
        Assert.Empty(stack.GetOperations());
    }
}
