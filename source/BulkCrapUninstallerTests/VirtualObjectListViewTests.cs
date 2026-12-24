using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using BrightIdeasSoftware;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class VirtualObjectListViewTests
    {
        [TestMethod]
        public void FastObjectListView_SetObjects_SetsVirtualListSize()
        {
            using var list = new FastObjectListView();
            list.Columns.Add(new OLVColumn("Name", null));

            list.SetObjects(new[] { "a", "b", "c" });

            Assert.AreEqual(3, ((ListView)list).VirtualListSize);
            Assert.AreEqual(3, list.GetItemCount());
        }

        [TestMethod]
        public void FastObjectListView_SetObjectsTwice_UpdatesVirtualListSize()
        {
            using var list = new FastObjectListView();
            list.Columns.Add(new OLVColumn("Name", null));

            list.SetObjects(new[] { "a", "b", "c" });
            list.SetObjects(new[] { "a" });

            Assert.AreEqual(1, ((ListView)list).VirtualListSize);
        }

        [TestMethod]
        public void TreeListView_ShowsRootsAndExpandedChildren()
        {
            var children = new Dictionary<string, string[]> { { "root", new[] { "child1", "child2" } } };

            using var tree = new TreeListView();
            tree.Columns.Add(new OLVColumn("Name", null));
            tree.CanExpandGetter = x => children.ContainsKey((string)x);
            tree.ChildrenGetter = x => children[(string)x];

            tree.Roots = new[] { "root", "other" };
            Assert.AreEqual(2, ((ListView)tree).VirtualListSize);

            tree.ExpandAll();
            Assert.AreEqual(4, ((ListView)tree).VirtualListSize);
            CollectionAssert.AreEquivalent(new[] { "root", "child1", "child2", "other" },
                Enumerable.Range(0, 4).Select(i => (string)tree.GetModelObject(i)).ToArray());
        }

        private class OldName { private int virtualListSize = 0; public int Read() => virtualListSize; }
        private class NewName { private int _virtualListSize = 0; public int Read() => _virtualListSize; }
        private class BothNames { private int _virtualListSize = 0; private int virtualListSize = 0; public int Read() => _virtualListSize + virtualListSize; }

        [TestMethod]
        public void FindVirtualListSizeField_FindsEitherName_AndPrefersTheNewOne()
        {
            Assert.AreEqual("_virtualListSize", VirtualObjectListView.FindVirtualListSizeField(typeof(ListView))?.Name);
            Assert.AreEqual("virtualListSize", VirtualObjectListView.FindVirtualListSizeField(typeof(OldName))?.Name);
            Assert.AreEqual("_virtualListSize", VirtualObjectListView.FindVirtualListSizeField(typeof(NewName))?.Name);
            Assert.AreEqual("_virtualListSize", VirtualObjectListView.FindVirtualListSizeField(typeof(BothNames))?.Name);
        }

        // A missing field must not stop the program: the setter falls back to the property of the base class
        [TestMethod]
        public void FindVirtualListSizeField_TypeWithoutTheField_ReturnsNull()
        {
            Assert.IsNull(VirtualObjectListView.FindVirtualListSizeField(typeof(string)));
        }
    }
}
