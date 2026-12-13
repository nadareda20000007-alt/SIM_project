/**
 * BST tests (P5). Run: java BSTTest
 * Each line prints PASS or FAIL. A FAIL names the person whose method to look at.
 */
public class BSTTest {
    static int passed = 0, failed = 0;

    static void check(String name, boolean ok) {
        if (ok) { passed++; System.out.println("  PASS  " + name); }
        else    { failed++; System.out.println("  FAIL  " + name); }
    }

    static Product mk(int id, int price) { return new Product(id, "P" + id, "Cat", price, 5); }

    static ProductBST build(int[][] idPrice) {
        ProductBST t = new ProductBST();
        for (int i = 0; i < idPrice.length; i++) t.insert(mk(idPrice[i][0], idPrice[i][1]));
        return t;
    }

    /** All products in order, via searchRange over the whole price span. */
    static Product[] all(ProductBST t) { return t.searchRange(0, Integer.MAX_VALUE); }

    /** True if the products are strictly increasing by (price, id) and the count equals t.size(). */
    static boolean sortedAndCounted(ProductBST t) {
        Product[] a = all(t);
        if (a.length != t.size()) return false;
        for (int i = 1; i < a.length; i++) {
            if (t.compare(a[i - 1], a[i]) >= 0) return false;
        }
        return true;
    }

    public static void main(String[] args) {
        testEmpty();
        testSkewedAndHeight();
        testHandDrawnTrees();
        testEqualPrices();
        testDelete();
        testRange();
        testClosest();
        testTopK();
        testDisplay();
        testRandomStress();
        System.out.println("\nBSTTest finished: " + passed + " passed, " + failed + " failed.");
        if (failed > 0) System.exit(1);
    }

    // ------------------------------------------------------------------
    static void testEmpty() {
        System.out.println("[Empty tree - every method must be safe]  (P2/P3/P4/P5)");
        ProductBST t = new ProductBST();
        boolean safe = true;
        try {
            t.inorder(); t.preorder(); t.postorder(); t.inorderDescending();
            t.display(); t.displayStats();
        } catch (Exception e) { safe = false; }
        check("traversals/display/stats do not throw", safe);
        check("size 0, height 0, leaves 0, isEmpty", t.size() == 0 && t.height() == 0 && t.countLeaves() == 0 && t.isEmpty());
        check("findMin/findMax are null", t.findMin() == null && t.findMax() == null);
        check("searchPrice returns empty array, not null", t.searchPrice(5) != null && t.searchPrice(5).length == 0);
        check("searchRange returns empty array", t.searchRange(1, 10).length == 0);
        check("findClosest is null", t.findClosest(100) == null);
        check("topK returns empty arrays", t.topKCheapest(3).length == 0 && t.topKExpensive(3).length == 0);
        check("delete on empty tree returns false", !t.delete(mk(1, 1)));
    }

    static void testSkewedAndHeight() {
        System.out.println("[Skewed trees, height and leaves]  (P2)");
        ProductBST up = new ProductBST();
        for (int i = 1; i <= 5; i++) up.insert(mk(1000 + i, i * 100));
        check("ascending insert: height 5, leaves 1, size 5", up.height() == 5 && up.countLeaves() == 1 && up.size() == 5);
        ProductBST down = new ProductBST();
        for (int i = 5; i >= 1; i--) down.insert(mk(1000 + i, i * 100));
        check("descending insert: height 5, leaves 1", down.height() == 5 && down.countLeaves() == 1);
        ProductBST one = build(new int[][]{{1001, 50}});
        check("single node: height 1, leaves 1", one.height() == 1 && one.countLeaves() == 1);
        check("findMin/findMax on skewed", up.findMin().getPrice() == 100 && up.findMax().getPrice() == 500);
    }

    static void testHandDrawnTrees() {
        System.out.println("[Hand-drawn trees]  (P2, P5)");
        // 1000 root, 500 left, 1500 right  => height 2, leaves 2
        ProductBST a = build(new int[][]{{1001, 1000}, {1002, 500}, {1003, 1500}});
        check("1000/500/1500: height 2, leaves 2", a.height() == 2 && a.countLeaves() == 2);
        // 500; 300 200 400 ; 700 600 800  => perfect tree, height 3, leaves 4
        ProductBST b = build(new int[][]{{1, 500}, {2, 300}, {3, 700}, {4, 200}, {5, 400}, {6, 600}, {7, 800}});
        check("perfect 7-node tree: height 3, leaves 4", b.height() == 3 && b.countLeaves() == 4);
        System.out.println("  (visual check of the perfect tree, root on the left, largest on top:)");
        b.display();
    }

    static void testEqualPrices() {
        System.out.println("[Equal prices]  (P2)");
        // PDF example: 500, 300, 700, 300 (second 300 has the larger ID, so it goes RIGHT of the first 300)
        ProductBST t = build(new int[][]{{1001, 500}, {1002, 300}, {1003, 700}, {1004, 300}});
        BSTNode root = t.getRoot();
        check("second 300 sits to the right of the first 300",
                root.left.product.getProductId() == 1002 && root.left.right != null
                        && root.left.right.product.getProductId() == 1004);
        Product[] r = t.searchPrice(300);
        check("searchPrice(300) returns both, ascending ID", r.length == 2 && r[0].getProductId() == 1002 && r[1].getProductId() == 1004);

        // many equal prices inserted in scrambled ID order, plus others around them
        ProductBST m = build(new int[][]{{1005, 300}, {1001, 300}, {1009, 300}, {1003, 300}, {1007, 300}, {1002, 300},
                {1010, 100}, {1011, 900}, {1012, 300}});
        Product[] s = m.searchPrice(300);
        boolean ascending = true;
        for (int i = 1; i < s.length; i++) if (s[i - 1].getProductId() >= s[i].getProductId()) ascending = false;
        check("7 equal prices: all 7 found, ascending IDs", s.length == 7 && ascending);
        check("price with no match returns empty array", m.searchPrice(301).length == 0);
        check("tree stays sorted and counted", sortedAndCounted(m));
    }

    static void testDelete() {
        System.out.println("[Delete: leaf, one child, two children, root, equal prices]  (P3)");
        int[][] data = {{1, 500}, {2, 300}, {3, 700}, {4, 200}, {5, 400}, {6, 600}, {7, 800}};
        ProductBST t = build(data);
        Product p4 = t.searchPrice(200)[0];
        check("delete leaf (200)", t.delete(p4) && t.size() == 6 && sortedAndCounted(t) && t.searchPrice(200).length == 0);

        t = build(data);
        t.delete(t.searchPrice(200)[0]);            // 300 now has one child (400)
        check("delete node with ONE child (300)", t.delete(t.searchPrice(300)[0]) && t.size() == 5 && sortedAndCounted(t));

        t = build(data);
        check("delete node with TWO children (700)", t.delete(t.searchPrice(700)[0]) && t.size() == 6 && sortedAndCounted(t));

        t = build(data);
        check("delete ROOT (500)", t.delete(t.searchPrice(500)[0]) && t.size() == 6 && sortedAndCounted(t)
                && t.findMin().getPrice() == 200 && t.findMax().getPrice() == 800);

        // PDF example: two products priced 300 (IDs 1002 and 1005). Deleting 1005 must keep 1002.
        ProductBST e = build(new int[][]{{1001, 500}, {1002, 300}, {1005, 300}, {1003, 700}});
        Product[] before = e.searchPrice(300);
        Product victim = before[1];
        check("equal prices: delete ID 1005, keep ID 1002",
                e.delete(victim) && e.searchPrice(300).length == 1 && e.searchPrice(300)[0].getProductId() == 1002
                        && e.size() == 3);
        check("delete a product that is not in the tree returns false and size is unchanged",
                !e.delete(mk(9999, 123)) && e.size() == 3);

        // delete everything one by one
        ProductBST z = build(data);
        Product[] list = all(z);
        boolean ok = true;
        for (int i = 0; i < list.length; i++) {
            ok = ok && z.delete(list[i]) && sortedAndCounted(z);
        }
        check("deleting every node one by one leaves an empty, valid tree", ok && z.size() == 0 && z.isEmpty());

        // the price-change order used by StoreService.updatePrice: delete(old) -> setPrice -> insert
        ProductBST u = build(data);
        Product p = u.searchPrice(300)[0];
        u.delete(p); p.setPrice(900); u.insert(p);
        check("update price (delete, setPrice, insert) keeps order and size",
                sortedAndCounted(u) && u.size() == 7 && u.searchPrice(900)[0] == p && u.searchPrice(300).length == 0);
    }

    static void testRange() {
        System.out.println("[searchRange]  (P4)");
        ProductBST t = build(new int[][]{{1, 100}, {2, 100}, {3, 200}, {4, 200}, {5, 150}, {6, 400}, {7, 50}, {8, 100}, {9, 200}});
        Product[] r = t.searchRange(100, 200);
        check("inclusive edges, duplicates at BOTH boundaries: 3x100 + 1x150 + 3x200 = 7", r.length == 7);
        boolean asc = true;
        for (int i = 1; i < r.length; i++) if (t.compare(r[i - 1], r[i]) >= 0) asc = false;
        check("range result is ascending", asc);
        check("range with no matches", t.searchRange(201, 399).length == 0);
        check("min > max gives empty array", t.searchRange(300, 100).length == 0);
        check("min == max behaves like searchPrice", t.searchRange(150, 150).length == 1);
        check("range covering everything", t.searchRange(0, 1000).length == 9);
    }

    static void testClosest() {
        System.out.println("[findClosest]  (P4)");
        ProductBST t = build(new int[][]{{1, 100}, {2, 200}, {3, 400}});
        check("budget 150: tie between 100 and 200 -> 100 (lower price)", t.findClosest(150).getPrice() == 100);
        check("exact match", t.findClosest(200).getPrice() == 200);
        check("budget below all -> cheapest", t.findClosest(1).getPrice() == 100);
        check("budget above all -> most expensive", t.findClosest(10000).getPrice() == 400);
        check("budget 330 -> 400 (distance 70 beats 130)", t.findClosest(330).getPrice() == 400);

        ProductBST d = build(new int[][]{{1005, 100}, {1002, 100}, {1009, 100}, {1003, 200}, {1001, 200}});
        check("equal prices: exact budget -> lowest ID (1002)", d.findClosest(100).getProductId() == 1002);
        check("equal prices: floor side, lowest ID (1002)", d.findClosest(120).getProductId() == 1002);
        check("equal prices: ceiling side, lowest ID (1001)", d.findClosest(190).getProductId() == 1001);
        check("tie across equal prices -> lower price, then lower ID", d.findClosest(150).getProductId() == 1002);
    }

    static void testTopK() {
        System.out.println("[topKCheapest / topKExpensive]  (P4)");
        // 31 products, prices 10..310, inserted so the tree is fairly balanced
        ProductBST t = new ProductBST();
        int[] order = {16, 8, 24, 4, 12, 20, 28, 2, 6, 10, 14, 18, 22, 26, 30, 1, 3, 5, 7, 9, 11, 13, 15, 17, 19, 21, 23, 25, 27, 29, 31};
        for (int i = 0; i < order.length; i++) t.insert(mk(1000 + order[i], order[i] * 10));
        Product[] c = t.topKCheapest(3);
        check("3 cheapest are 10,20,30", c.length == 3 && c[0].getPrice() == 10 && c[1].getPrice() == 20 && c[2].getPrice() == 30);
        int visits = t.visitCount;
        check("topKCheapest(3) visits only about K nodes (visited " + visits + " of 31, height " + t.height() + ")",
                visits <= 3 + t.height());
        Product[] e = t.topKExpensive(3);
        check("3 most expensive are 310,300,290", e.length == 3 && e[0].getPrice() == 310 && e[1].getPrice() == 300 && e[2].getPrice() == 290);
        check("topKExpensive(3) visits only about K nodes (visited " + t.visitCount + ")", t.visitCount <= 3 + t.height());
        check("K larger than size returns all 31", t.topKCheapest(100).length == 31 && t.topKExpensive(100).length == 31);
        check("K = 0 and K < 0 return empty arrays", t.topKCheapest(0).length == 0 && t.topKExpensive(-4).length == 0);
        ProductBST s = build(new int[][]{{1, 100}, {2, 100}, {3, 100}});
        check("top-K with equal prices keeps ID order", s.topKCheapest(2)[0].getProductId() == 1 && s.topKCheapest(2)[1].getProductId() == 2);
    }

    static void testDisplay() {
        System.out.println("[display / displayStats]  (P5)  (read the output below)");
        ProductBST t = build(new int[][]{{1001, 1000}, {1002, 500}, {1003, 1500}});
        t.display();
        t.displayStats();
        System.out.println("  (manual check: expected 1500 on top, 1000 in the middle, 500 at the bottom, height 2, leaves 2)");
    }

    // ------------------------------------------------------------------ randomized comparison with brute force
    static int seed = 12345;
    static int rnd(int bound) {
        seed = (seed * 1103515245 + 12345) & 0x7fffffff;
        return (seed >> 8) % bound;
    }

    static void testRandomStress() {
        System.out.println("[Random stress: BST vs brute-force scan, many equal prices]  (P2/P3/P4)");
        ProductBST t = new ProductBST();
        Product[] alive = new Product[200];
        int aliveCount = 0, nextId = 1;
        boolean ok = true;
        String firstProblem = "";
        for (int step = 0; step < 600 && ok; step++) {
            if (aliveCount == 0 || (rnd(3) != 0 && aliveCount < 150)) {
                Product p = mk(nextId++, 1 + rnd(15));              // only 15 distinct prices => lots of ties
                t.insert(p);
                alive[aliveCount++] = p;
            } else {
                int k = rnd(aliveCount);
                if (!t.delete(alive[k])) { ok = false; firstProblem = "delete failed at step " + step; }
                alive[k] = alive[--aliveCount];
            }
            if (t.size() != aliveCount) { ok = false; firstProblem = "size mismatch at step " + step; }
            if (!sortedAndCounted(t)) { ok = false; firstProblem = "order broken at step " + step; }

            // compare queries with brute force
            int lo = 1 + rnd(15), hi = lo + rnd(6), budget = rnd(20), k = rnd(8);
            int expectRange = 0, expectPrice = 0;
            for (int i = 0; i < aliveCount; i++) {
                int pr = alive[i].getPrice();
                if (pr >= lo && pr <= hi) expectRange++;
                if (pr == lo) expectPrice++;
            }
            if (t.searchRange(lo, hi).length != expectRange) { ok = false; firstProblem = "searchRange count at step " + step; }
            if (t.searchPrice(lo).length != expectPrice) { ok = false; firstProblem = "searchPrice count at step " + step; }

            Product best = null;
            for (int i = 0; i < aliveCount; i++) {
                Product c = alive[i];
                if (best == null) { best = c; continue; }
                int dc = Math.abs(c.getPrice() - budget), db = Math.abs(best.getPrice() - budget);
                if (dc < db || (dc == db && t.compare(c, best) < 0)) best = c;
            }
            if (t.findClosest(budget) != best) { ok = false; firstProblem = "findClosest at step " + step; }

            Product[] cheap = t.topKCheapest(k);
            int expectLen = k < aliveCount ? k : aliveCount;
            if (cheap.length != expectLen) { ok = false; firstProblem = "topK length at step " + step; }
            for (int i = 1; i < cheap.length; i++) if (t.compare(cheap[i - 1], cheap[i]) >= 0) { ok = false; firstProblem = "topK order at step " + step; }
            Product[] exp = t.topKExpensive(k);
            for (int i = 1; i < exp.length; i++) if (t.compare(exp[i - 1], exp[i]) <= 0) { ok = false; firstProblem = "topKExpensive order at step " + step; }
        }
        check("600 random inserts/deletes; every query matches brute force" + (ok ? "" : " (" + firstProblem + ")"), ok);
    }
}
