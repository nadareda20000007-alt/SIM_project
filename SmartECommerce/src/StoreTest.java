import java.io.ByteArrayOutputStream;
import java.io.PrintStream;

/** Scripted end-to-end scenarios (P10), no keyboard input. Run: java StoreTest */
public class StoreTest {
    static int passed = 0, failed = 0;

    static void check(String name, boolean ok) {
        if (ok) { passed++; System.out.println("  PASS  " + name); }
        else    { failed++; System.out.println("  FAIL  " + name); }
    }

    /** BST and hash hold the same objects and the same count. */
    static boolean inSync(StoreService s) {
        int found = 0;
        for (int id = Constants.FIRST_PRODUCT_ID; id < s.ids.peekNextProductId(); id++) {
            Product p = s.hash.search(id);
            if (p == null) continue;
            found++;
            Product[] same = s.bst.searchPrice(p.getPrice());
            boolean reachable = false;
            for (int i = 0; i < same.length; i++) if (same[i] == p) reachable = true;
            if (!reachable) return false;
        }
        return found == s.hash.count() && s.bst.size() == s.hash.count();
    }

    static boolean ascending(StoreService s) {
        Product[] a = s.filterByRange(0, Integer.MAX_VALUE);
        for (int i = 1; i < a.length; i++) if (s.bst.compare(a[i - 1], a[i]) >= 0) return false;
        return a.length == s.bst.size();
    }

    /** Runs a displayRecentlyViewed() call and returns what it printed. */
    static String captureRecent(StoreService s) {
        PrintStream old = System.out;
        ByteArrayOutputStream buf = new ByteArrayOutputStream();
        System.setOut(new PrintStream(buf));
        s.displayRecentlyViewed();
        System.setOut(old);
        return buf.toString();
    }

    public static void main(String[] args) {
        s1(); s2(); s3(); s4(); s5(); s6(); s7(); s8(); s9(); s10(); s11(); s12();
        System.out.println("\nStoreTest finished: " + passed + " passed, " + failed + " failed.");
        if (failed > 0) System.exit(1);
    }

    static void s1() {
        System.out.println("[1] Start empty: everything safe; first IDs 1001 / 5001");
        StoreService s = new StoreService();
        boolean safe = true;
        try {
            s.browseAscending(); s.browseDescending(); s.displayCart(); s.displayRecentlyViewed();
            s.displayTree(); s.displayStats(); s.dashboard(); s.displayHashTable(); s.displayQueue();
        } catch (Exception e) { safe = false; }
        check("all displays are safe on an empty store", safe);
        check("queries on empty store return empty / null",
                s.searchByPrice(5).length == 0 && s.filterByRange(1, 9).length == 0 && s.recommendClosest(5) == null
                        && s.recommendCheapest(3).length == 0 && s.searchById(1001) == null);
        check("processNextOrder on empty queue is null", s.processNextOrder() == null);
        check("checkout of empty cart -> ERR_CART_EMPTY", s.checkout() == Constants.ERR_CART_EMPTY);
        Product p = s.addProduct("Laptop", "Electronics", 15000, 3);
        check("first product ID is 1001", p != null && p.getProductId() == 1001);
        s.addToCart(1001, 1);
        s.checkout();
        check("first order ID is 5001", s.getLastOrderId() == 5001);
        check("addProduct rejects price 0 / negative stock",
                s.addProduct("x", "y", 0, 1) == null && s.addProduct("x", "y", 5, -1) == null);
        check("rejected adds consume no ID (next is 1002)", s.ids.peekNextProductId() == 1002);
    }

    static void s2() {
        System.out.println("[2] Duplicate prices: searchByPrice returns all");
        StoreService s = new StoreService();
        s.addProduct("A", "c", 300, 1); s.addProduct("B", "c", 500, 1);
        s.addProduct("C", "c", 300, 1); s.addProduct("D", "c", 300, 1);
        check("3 products at price 300 found", s.searchByPrice(300).length == 3);
        check("synchronized", inSync(s));
    }

    static void s3() {
        System.out.println("[3] Delete then add: IDs are never reused");
        StoreService s = new StoreService();
        s.addProduct("A", "c", 100, 1); s.addProduct("B", "c", 200, 1); s.addProduct("C", "c", 300, 1);
        check("remove 1002 -> OK", s.removeProduct(1002) == Constants.OK);
        check("remove again -> ERR_NOT_FOUND", s.removeProduct(1002) == Constants.ERR_NOT_FOUND);
        Product n = s.addProduct("D", "c", 250, 1);
        check("new product gets 1004, not 1002", n.getProductId() == 1004);
        check("synchronized, size 3", inSync(s) && s.bst.size() == 3);
    }

    static void s4() {
        System.out.println("[4] Update price: BST order stays correct, hash still finds the same object");
        StoreService s = new StoreService();
        Product a = s.addProduct("A", "c", 100, 1);
        s.addProduct("B", "c", 200, 1); s.addProduct("C", "c", 300, 1);
        check("update 1001 to 250 -> OK", s.updatePrice(1001, 250) == Constants.OK);
        check("inorder still sorted", ascending(s));
        check("hash returns the SAME object (==)", s.hash.search(1001) == a && a.getPrice() == 250);
        check("BST finds it at the new price, not the old", s.searchByPrice(250).length == 1 && s.searchByPrice(100).length == 0);
        check("invalid price / unknown ID rejected",
                s.updatePrice(1001, 0) == Constants.ERR_INVALID_VALUE && s.updatePrice(9999, 5) == Constants.ERR_NOT_FOUND);
        check("updateStock negative rejected, valid accepted",
                s.updateStock(1001, -1) == Constants.ERR_INVALID_VALUE && s.updateStock(1001, 7) == Constants.OK && a.getStock() == 7);
        check("synchronized", inSync(s));
    }

    static void s5() {
        System.out.println("[5] Removal refused when in cart or in a pending order");
        StoreService s = new StoreService();
        s.addProduct("A", "c", 100, 5); s.addProduct("B", "c", 200, 5);
        s.addToCart(1001, 1);
        check("in cart -> ERR_IN_CART, nothing deleted", s.removeProduct(1001) == Constants.ERR_IN_CART && inSync(s) && s.bst.size() == 2);
        s.checkout();
        check("in pending order -> ERR_IN_PENDING_ORDER", s.removeProduct(1001) == Constants.ERR_IN_PENDING_ORDER && s.bst.size() == 2);
        check("product not in any cart/order can be removed", s.removeProduct(1002) == Constants.OK && inSync(s));
        s.processNextOrder();
        check("after the order is processed, removal works", s.removeProduct(1001) == Constants.OK && inSync(s));
    }

    static void s6() {
        System.out.println("[6] Cart: quantities merge; more than stock rejected");
        StoreService s = new StoreService();
        s.addProduct("Pen", "c", 10, 5);
        s.addToCart(1001, 2);
        s.addToCart(1001, 3);
        check("2 + 3 merge into ONE line of quantity 5", s.cart.count() == 1 && s.cart.getQuantity(1001) == 5);
        check("adding 1 more (total 6 > stock 5) -> ERR_INSUFFICIENT_STOCK", s.addToCart(1001, 1) == Constants.ERR_INSUFFICIENT_STOCK
                && s.cart.getQuantity(1001) == 5);
        check("qty 0 -> ERR_INVALID_VALUE, unknown product -> ERR_NOT_FOUND",
                s.addToCart(1001, 0) == Constants.ERR_INVALID_VALUE && s.addToCart(4242, 1) == Constants.ERR_NOT_FOUND);
        check("removeFromCart works, then ERR_NOT_FOUND", s.removeFromCart(1001) == Constants.OK && s.removeFromCart(1001) == Constants.ERR_NOT_FOUND);
    }

    static void s7() {
        System.out.println("[7] Checkout success");
        StoreService s = new StoreService();
        Product p = s.addProduct("Pen", "c", 10, 5);
        s.addProduct("Book", "c", 40, 2);
        s.addToCart(1001, 3); s.addToCart(1002, 1);
        check("checkout OK", s.checkout() == Constants.OK);
        check("stock reduced (5->2, 2->1)", p.getStock() == 2 && s.hash.search(1002).getStock() == 1);
        check("cart cleared", s.cart.isEmpty());
        check("one order queued, ID 5001", s.orders.count() == 1 && s.getLastOrderId() == 5001);
        Order o = s.orders.peek();
        check("order total uses original prices (3*10 + 40 = 70)", o.getTotal() == 70 && o.getItemCount() == 2);
    }

    static void s8() {
        System.out.println("[8] Checkout failure changes nothing");
        StoreService s = new StoreService();
        Product a = s.addProduct("A", "c", 10, 5);
        Product b = s.addProduct("B", "c", 20, 5);
        s.addToCart(1001, 2); s.addToCart(1002, 4);
        s.updateStock(1002, 1);                         // admin lowers stock below what is in the cart
        int nextOrder = s.ids.peekNextOrderId();
        check("one line over stock -> ERR_INSUFFICIENT_STOCK", s.checkout() == Constants.ERR_INSUFFICIENT_STOCK);
        check("cart, stock, queue and order counter all unchanged",
                s.cart.count() == 2 && s.cart.getQuantity(1001) == 2 && s.cart.getQuantity(1002) == 4
                        && a.getStock() == 5 && b.getStock() == 1 && s.orders.count() == 0
                        && s.ids.peekNextOrderId() == nextOrder);

        // queue full: 5 orders pending, the 6th is refused
        StoreService f = new StoreService();
        Product p = f.addProduct("P", "c", 10, 100);
        for (int i = 0; i < Constants.ORDER_QUEUE_CAPACITY; i++) { f.addToCart(1001, 1); f.checkout(); }
        check("queue holds 5 orders", f.orders.isFull() && f.orders.count() == 5);
        f.addToCart(1001, 2);
        int stockBefore = p.getStock(), idBefore = f.ids.peekNextOrderId();
        check("6th checkout -> ERR_QUEUE_FULL", f.checkout() == Constants.ERR_QUEUE_FULL);
        check("nothing changed (cart kept, stock same, no ID consumed)",
                f.cart.getQuantity(1001) == 2 && p.getStock() == stockBefore && f.ids.peekNextOrderId() == idBefore
                        && f.orders.count() == 5);
    }

    static void s9() {
        System.out.println("[9] Price change after checkout: pending order keeps the old price");
        StoreService s = new StoreService();
        s.addProduct("Pen", "c", 10, 5);
        s.addToCart(1001, 2);
        s.checkout();
        s.updatePrice(1001, 99);
        Order o = s.orders.peek();
        check("pending order still says 10 per unit (total 20)", o.getItem(0).getUnitPrice() == 10 && o.getTotal() == 20);
        s.addToCart(1001, 1);
        s.checkout();
        s.processNextOrder();
        Order second = s.processNextOrder();
        check("a later order uses the new price (99)", second.getTotal() == 99);
        System.out.println("  (receipt of the second order:)");
        second.printReceipt();
    }

    static void s10() {
        System.out.println("[10] Process orders FIFO; stock is not reduced again");
        StoreService s = new StoreService();
        Product p = s.addProduct("Pen", "c", 10, 10);
        s.addToCart(1001, 1); s.checkout();   // 5001
        s.addToCart(1001, 2); s.checkout();   // 5002
        s.addToCart(1001, 3); s.checkout();   // 5003
        int stockAfterCheckouts = p.getStock();
        check("stock after 3 checkouts is 10-1-2-3 = 4", stockAfterCheckouts == 4);
        Order a = s.processNextOrder(), b = s.processNextOrder(), c = s.processNextOrder();
        check("processed in order 5001, 5002, 5003", a.getOrderId() == 5001 && b.getOrderId() == 5002 && c.getOrderId() == 5003);
        check("stock unchanged by processing", p.getStock() == stockAfterCheckouts);
        check("queue now empty -> null", s.processNextOrder() == null);

        // circular wrap-around at the queue level: enqueue 5, dequeue 2, enqueue 2 more
        OrderQueue q = new OrderQueue();
        for (int i = 1; i <= 5; i++) q.enqueue(new Order(i, new OrderItem[0]));
        check("6th enqueue refused when full", !q.enqueue(new Order(99, new OrderItem[0])));
        q.dequeue(); q.dequeue();
        check("after 2 dequeues, 2 more fit (wrap-around)", q.enqueue(new Order(6, new OrderItem[0])) && q.enqueue(new Order(7, new OrderItem[0])) && q.isFull());
        int[] expected = {3, 4, 5, 6, 7};
        boolean fifo = true;
        for (int i = 0; i < expected.length; i++) if (q.dequeue().getOrderId() != expected[i]) fifo = false;
        check("order after wrap-around is 3,4,5,6,7", fifo && q.isEmpty() && q.dequeue() == null);
    }

    static void s11() {
        System.out.println("[11] Recently viewed stack");
        StoreService s = new StoreService();
        for (int i = 0; i < 3; i++) s.addProduct("Item" + i, "c", 10 + i, 1);
        for (int i = 0; i < 11; i++) s.searchById(1001);
        check("11 successful lookups leave exactly 1 item", s.history.count() == 1);
        s.searchById(1002); s.searchById(1003);
        check("failed lookup does not push", s.searchById(9999) == null && s.history.count() == 3);
        s.searchByPrice(10); s.recommendClosest(10);
        check("price search / recommendations do not push", s.history.count() == 3);
        check("most recent first", s.history.getAt(0) == 1003 && s.history.getAt(2) == 1001);
        s.removeProduct(1002);
        String out = captureRecent(s);
        check("deleted product is skipped in the display", !out.contains("Item1") && out.contains("Item2") && out.contains("Item0"));

        RecentStack st = new RecentStack();
        check("empty stack pop/peek return -1", st.pop() == Constants.NO_ID && st.peek() == Constants.NO_ID);
        for (int i = 1; i <= Constants.HISTORY_CAPACITY; i++) st.push(i);
        check("10 pushes fill it", st.isFull() && st.count() == 10);
        st.push(11);
        check("11th push clears the first 10 and leaves exactly 1", st.count() == 1 && st.peek() == 11);
    }

    static void s12() {
        System.out.println("[12] Recommendations: tie -> lower price then lower ID; out-of-stock shown and marked");
        StoreService s = new StoreService();
        s.addProduct("Low", "c", 100, 2);
        s.addProduct("High", "c", 200, 0);
        s.addProduct("Top", "c", 400, 1);
        check("budget 150 -> the 100 product", s.recommendClosest(150).getPrice() == 100);
        check("budget 190 -> the out-of-stock 200 product is recommended", s.recommendClosest(190).getPrice() == 200);
        check("its text carries the OUT OF STOCK marker", s.recommendClosest(190).toString().contains("** OUT OF STOCK **"));
        check("cheapest 2 includes the out-of-stock one", s.recommendCheapest(2).length == 2 && s.recommendCheapest(2)[1].isOutOfStock());
        check("K bigger than catalog returns all 3", s.recommendExpensive(10).length == 3);
        check("range 100..200 includes both edges", s.filterByRange(100, 200).length == 2);
        s.addProduct("Twin", "c", 100, 1);
        check("equal prices: budget 100 -> lowest ID (1001)", s.recommendClosest(100).getProductId() == 1001);
        check("final sync", inSync(s));
    }
}
