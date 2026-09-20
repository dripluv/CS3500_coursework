// <authors> Zhifang Xiao
// </authors>
// <date> 2026.09.19
// </date>


namespace DependencyGraphTests;

using DependencyGraph;

/// <summary>
///   This is a test class for DependencyGraphTest and is intended
///   to contain all DependencyGraphTest Unit Tests
/// </summary>
[TestClass]
public class DependencyGraphTests
{
    /// <summary>
    ///   Stress tests the DependencyGraph class by building a large graph, repeatedly adding and removing dependencies.
    ///   Comparing the result with expected result to make sure it's correct.
    /// </summary>
    [TestMethod]
    [Timeout(2000, CooperativeCancellation = true)] // 2 second run time limit
    public void StressTest()
    {
        DependencyGraph dg = new();

        // Create node names.
        const int size = 200;
        string[] letters = new string[size];
        for (int i = 0; i < size; i++)
        {
            letters[i] = string.Empty + ((char)('a' + i));
        }

        // Expected results.
        HashSet<string>[] dependents = new HashSet<string>[size];
        HashSet<string>[] dependees = new HashSet<string>[size];
        for (int i = 0; i < size; i++)
        {
            dependents[i] = [];
            dependees[i] = [];
        }

        // Add a large number of dependencies.
        for (int i = 0; i < size; i++)
        {
            for (int j = i + 1; j < size; j++)
            {
                dg.AddDependency(letters[i], letters[j]);
                dependents[i].Add(letters[j]);
                dependees[j].Add(letters[i]);
            }
        }

        // Remove some of the dependencies.
        for (int i = 0; i < size; i++)
        {
            for (int j = i + 4; j < size; j += 4)
            {
                dg.RemoveDependency(letters[i], letters[j]);
                dependents[i].Remove(letters[j]);
                dependees[j].Remove(letters[i]);
            }
        }

        // Add some dependencies again.
        for (int i = 0; i < size; i++)
        {
            for (int j = i + 1; j < size; j += 2)
            {
                dg.AddDependency(letters[i], letters[j]);
                dependents[i].Add(letters[j]);
                dependees[j].Add(letters[i]);
            }
        }

        // Remove another part of the dependencies.
        for (int i = 0; i < size; i += 2)
        {
            for (int j = i + 3; j < size; j += 3)
            {
                dg.RemoveDependency(letters[i], letters[j]);
                dependents[i].Remove(letters[j]);
                dependees[j].Remove(letters[i]);
            }
        }

        // Compare the graph with expected results.
        for (int i = 0; i < size; i++)
        {
            Assert.IsTrue(dependents[i].SetEquals(new HashSet<string>(dg.GetDependents(letters[i]))));
            Assert.IsTrue(dependees[i].SetEquals(new HashSet<string>(dg.GetDependees(letters[i]))));
        }
    }

    [TestMethod]
    public void Constructor_NewGraph_IsEmpty()
    {
        DependencyGraph graph = new();

        Assert.AreEqual(0, graph.Size);
        Assert.IsFalse(graph.HasDependents("A"));
        Assert.IsFalse(graph.HasDependees("A"));

        CollectionAssert.AreEquivalent(
            new List<string>(),
            graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(
            new List<string>(),
            graph.GetDependees("A").ToList());
    }

    [TestMethod]
    public void AddDependency_NewDependency_UpdatesGraphCorrectly()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");

        Assert.AreEqual(1, graph.Size);
        Assert.IsTrue(graph.HasDependents("A"));
        Assert.IsTrue(graph.HasDependees("B"));

        CollectionAssert.AreEquivalent(
            new List<string> { "B" },
            graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(
            new List<string> { "A" },
            graph.GetDependees("B").ToList());
    }

    [TestMethod]
    public void AddDependency_DuplicateDependency_DoesNotChangeGraph()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");
        graph.AddDependency("A", "B");

        Assert.AreEqual(1, graph.Size);

        CollectionAssert.AreEquivalent(
            new List<string> { "B" },
            graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(
            new List<string> { "A" },
            graph.GetDependees("B").ToList());
    }

    [TestMethod]
    public void AddDependency_MultipleRelations_ReturnsCorrectSets()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");
        graph.AddDependency("A", "C");
        graph.AddDependency("D", "B");

        Assert.AreEqual(3, graph.Size);

        CollectionAssert.AreEquivalent(new List<string> { "B", "C" }, graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A", "D" }, graph.GetDependees("B").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependees("C").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "B" }, graph.GetDependents("D").ToList());
    }

    [TestMethod]
    public void AddDependency_SelfDependency_Allowed()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "A");

        Assert.AreEqual(1, graph.Size);
        Assert.IsTrue(graph.HasDependents("A"));
        Assert.IsTrue(graph.HasDependees("A"));

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependees("A").ToList());

        graph.RemoveDependency("A", "A");

        Assert.AreEqual(0, graph.Size);
        Assert.IsFalse(graph.HasDependents("A"));
        Assert.IsFalse(graph.HasDependees("A"));
    }

    [TestMethod]
    public void AddDependency_Cycle_Allowed()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");
        graph.AddDependency("B", "A");

        Assert.AreEqual(2, graph.Size);

        CollectionAssert.AreEquivalent(new List<string> { "B" }, graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "B" }, graph.GetDependees("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependents("B").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependees("B").ToList());
    }

    [TestMethod]
    public void RemoveDependency_ExistingDependency_UpdatesGraphCorrectly()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");
        graph.AddDependency("A", "C");
        graph.AddDependency("D", "B");

        graph.RemoveDependency("A", "B");

        Assert.AreEqual(2, graph.Size);

        CollectionAssert.AreEquivalent(new List<string> { "C" }, graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "D" }, graph.GetDependees("B").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependees("C").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "B" }, graph.GetDependents("D").ToList());
    }

    [TestMethod]
    public void RemoveDependency_MissingDependency_DoesNotChangeGraph()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");

        graph.RemoveDependency("X", "Y");
        graph.RemoveDependency("A", "X");

        Assert.AreEqual(1, graph.Size);

        CollectionAssert.AreEquivalent(new List<string> { "B" }, graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependees("B").ToList());
    }

    [TestMethod]
    public void RemoveDependency_LastDependency_LeavesEmptyGraph()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");
        graph.RemoveDependency("A", "B");

        Assert.AreEqual(0, graph.Size);
        Assert.IsFalse(graph.HasDependents("A"));
        Assert.IsFalse(graph.HasDependees("B"));

        CollectionAssert.AreEquivalent(new List<string>(), graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string>(), graph.GetDependees("B").ToList());
    }

    [TestMethod]
    public void ReplaceDependents_ExistingRelations_ReplacesOnlyDependents()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");
        graph.AddDependency("A", "C");
        graph.AddDependency("D", "A");

        graph.ReplaceDependents("A", new List<string> { "X", "Y" });

        Assert.AreEqual(3, graph.Size);

        CollectionAssert.AreEquivalent(new List<string> { "X", "Y" }, graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "D" }, graph.GetDependees("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependees("X").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependees("Y").ToList());

        Assert.IsFalse(graph.HasDependees("B"));
        Assert.IsFalse(graph.HasDependees("C"));
    }

    [TestMethod]
    public void ReplaceDependents_DuplicateInputs_StoresOneDependency()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");

        graph.ReplaceDependents("A", new List<string> { "X", "X" });

        Assert.AreEqual(1, graph.Size);

        CollectionAssert.AreEquivalent(new List<string> { "X" }, graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "A" }, graph.GetDependees("X").ToList());

        Assert.IsFalse(graph.HasDependees("B"));
    }

    [TestMethod]
    public void ReplaceDependents_EmptyInput_RemovesAllDependents()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "B");
        graph.AddDependency("A", "C");
        graph.AddDependency("D", "A");

        graph.ReplaceDependents("A", new List<string>());

        Assert.AreEqual(1, graph.Size);
        Assert.IsFalse(graph.HasDependents("A"));
        Assert.IsFalse(graph.HasDependees("B"));
        Assert.IsFalse(graph.HasDependees("C"));

        CollectionAssert.AreEquivalent(new List<string>(), graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "D" }, graph.GetDependees("A").ToList());
    }

    [TestMethod]
    public void ReplaceDependees_ExistingRelations_ReplacesOnlyDependees()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "C");
        graph.AddDependency("B", "C");
        graph.AddDependency("C", "D");

        graph.ReplaceDependees("C", new List<string> { "X", "Y" });

        Assert.AreEqual(3, graph.Size);

        CollectionAssert.AreEquivalent(new List<string> { "X", "Y" }, graph.GetDependees("C").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "D" }, graph.GetDependents("C").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "C" }, graph.GetDependents("X").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "C" }, graph.GetDependents("Y").ToList());

        Assert.IsFalse(graph.HasDependents("A"));
        Assert.IsFalse(graph.HasDependents("B"));
    }

    [TestMethod]
    public void ReplaceDependees_DuplicateInputs_StoresOneDependency()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "C");

        graph.ReplaceDependees("C", new List<string> { "X", "X" });

        Assert.AreEqual(1, graph.Size);

        CollectionAssert.AreEquivalent(new List<string> { "X" }, graph.GetDependees("C").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "C" }, graph.GetDependents("X").ToList());

        Assert.IsFalse(graph.HasDependents("A"));
    }

    [TestMethod]
    public void ReplaceDependees_EmptyInput_RemovesAllDependees()
    {
        DependencyGraph graph = new();

        graph.AddDependency("A", "C");
        graph.AddDependency("B", "C");
        graph.AddDependency("C", "D");

        graph.ReplaceDependees(
            "C",
            new List<string>());

        Assert.AreEqual(1, graph.Size);
        Assert.IsFalse(graph.HasDependees("C"));
        Assert.IsFalse(graph.HasDependents("A"));
        Assert.IsFalse(graph.HasDependents("B"));

        CollectionAssert.AreEquivalent(new List<string>(), graph.GetDependees("C").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "D" }, graph.GetDependents("C").ToList());
    }

    [TestMethod]
    public void ReplaceMethods_MissingNode_AddsNewRelations()
    {
        DependencyGraph graph = new();

        graph.ReplaceDependents("A", new List<string> { "B", "C" });

        graph.ReplaceDependees("D", new List<string> { "E", "F" });

        Assert.AreEqual(4, graph.Size);

        CollectionAssert.AreEquivalent(new List<string> { "B", "C" }, graph.GetDependents("A").ToList());

        CollectionAssert.AreEquivalent(new List<string> { "E", "F" }, graph.GetDependees("D").ToList());
    }
}