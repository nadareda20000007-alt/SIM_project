/**
 * The brain of the store (P9). Keeps the BST and the hash table synchronized and enforces every store rule.
 * It returns result codes from Constants; the UI (Main) turns them into messages.
 * Fields are package-visible only so StoreTest (same package) can inspect them.
 */
public class StoreService {
    ProductBST bst = new ProductBST();
    ProductHashTable hash = new ProductHashTable();
    ShoppingCart cart = new ShoppingCart();
    OrderQueue orders = new OrderQueue();
    RecentStack history = new RecentStack();
    IdGenerator ids = new IdGenerator();

    private int lastOrderId;   // ID of the most recent successful checkout (read by the UI)

    public int getLastOrderId() { return lastOrderId; }

    // ===================== Admin: product management =====================

    /** Returns the new product, or null if price <= 0 or stock < 0. One Product object goes into BOTH structures. */
    public Product addProduct(String name, String category, int price, int stock) {
        if (price <= 0 || stock < 0) return null;
        Product p = new Product(ids.nextProductId(), name, category, price, stock);
        bst.insert(p);
        hash.insert(p);
        return p;
    }

    /** Both rejections are checked BEFORE anything is deleted. */
    public int removeProduct(int productId) {
        Product p = hash.search(productId);
        if (p == null) return Constants.ERR_NOT_FOUND;
        if (cart.contains(productId)) return Constants.ERR_IN_CART;
        if (orders.containsProduct(productId)) return Constants.ERR_IN_PENDING_ORDER;
        bst.delete(p);              // uses the product's current (price, id) key
        hash.remove(productId);
        return Constants.OK;
    }

    /** Order matters: (1) delete from BST with the OLD price, (2) setPrice, (3) insert again. */
    public int updatePrice(int productId, int newPrice) {
        if (newPrice <= 0) return Constants.ERR_INVALID_VALUE;
        Product p = hash.search(productId);
        if (p == null) return Constants.ERR_NOT_FOUND;
        bst.delete(p);
        p.setPrice(newPrice);
        bst.insert(p);
        // The hash table needs no change (same object). Pending orders keep old prices (OrderItem snapshot).
        return Constants.OK;
    }

    /** Stock does not affect the BST order. */
    public int updateStock(int productId, int newStock) {
        if (newStock < 0) return Constants.ERR_INVALID_VALUE;
        Product p = hash.search(productId);
        if (p == null) return Constants.ERR_NOT_FOUND;
        p.setStock(newStock);
        return Constants.OK;
    }

    // ===================== Customer: browsing and searching =====================

    public void browseAscending() {
        if (bst.isEmpty()) { System.out.println("No products in the catalog."); return; }
        bst.inorder();
    }

    public void browseDescending() {
        if (bst.isEmpty()) { System.out.println("No products in the catalog."); return; }
        bst.inorderDescending();
    }

    /** Only ID lookup pushes onto the history (and only when found). */
    public Product searchById(int productId) {
        Product p = hash.search(productId);
        if (p != null) history.push(productId);
        return p;
    }

    public Product[] searchByPrice(int price) { return bst.searchPrice(price); }
    public Product[] filterByRange(int min, int max) { return bst.searchRange(min, max); }
    public Product recommendClosest(int budget) { return bst.findClosest(budget); }
    public Product[] recommendCheapest(int k) { return bst.topKCheapest(k); }
    public Product[] recommendExpensive(int k) { return bst.topKExpensive(k); }

    /** Walks the stack most-recent first, looks each ID up in the hash, skips deleted products. */
    public void displayRecentlyViewed() {
        boolean any = false;
        for (int i = 0; i < history.count(); i++) {
            Product p = hash.search(history.getAt(i));
            if (p != null) {
                System.out.println(p);
                any = true;
            }
        }
        if (!any) System.out.println("No recently viewed products.");
    }

    // ===================== Cart =====================

    public int addToCart(int productId, int qty) {
        if (qty <= 0) return Constants.ERR_INVALID_VALUE;
        Product p = hash.search(productId);
        if (p == null) return Constants.ERR_NOT_FOUND;
        if (cart.getQuantity(productId) + qty > p.getStock()) return Constants.ERR_INSUFFICIENT_STOCK;
        cart.addItem(productId, qty);
        return Constants.OK;
    }

    public int removeFromCart(int productId) {
        if (!cart.removeItem(productId)) return Constants.ERR_NOT_FOUND;
        return Constants.OK;
    }

    public void displayCart() { cart.display(hash); }

    // ===================== Checkout (all-or-nothing) =====================

    public int checkout() {
        // STEP 1: validate everything, change NOTHING.
        if (cart.isEmpty()) return Constants.ERR_CART_EMPTY;
        if (orders.isFull()) return Constants.ERR_QUEUE_FULL;
        for (int i = 0; i < cart.count(); i++) {
            CartItem line = cart.getItemAt(i);
            Product p = hash.search(line.getProductId());
            if (p == null) return Constants.ERR_NOT_FOUND;
            if (line.getQuantity() > p.getStock()) return Constants.ERR_INSUFFICIENT_STOCK;
        }

        // STEP 2: every check passed, so now (and only now) change things.
        OrderItem[] items = new OrderItem[cart.count()];
        for (int i = 0; i < items.length; i++) {
            CartItem line = cart.getItemAt(i);
            Product p = hash.search(line.getProductId());
            items[i] = new OrderItem(p.getProductId(), p.getName(), line.getQuantity(), p.getPrice());
        }
        int orderId = ids.nextOrderId();                 // only now: a failed checkout never consumes an ID
        for (int i = 0; i < items.length; i++) {
            hash.search(items[i].getProductId()).reduceStock(items[i].getQuantity());   // stock reserved here, once
        }
        orders.enqueue(new Order(orderId, items));
        cart.clear();

        // STEP 3: remember the ID so the UI can print it.
        lastOrderId = orderId;
        return Constants.OK;
    }

    // ===================== Admin: process orders =====================

    /** Removes the OLDEST order. null if none (UI prints the message). Stock is NOT touched (already reserved). */
    public Order processNextOrder() {
        return orders.dequeue();
    }

    // ===================== Dashboard / stats / extra displays =====================

    public void dashboard() {
        System.out.println("===== DASHBOARD =====");
        System.out.println("Products (BST / hash): " + bst.size() + " / " + hash.count()
                + (bst.size() == hash.count() ? "" : "   ** OUT OF SYNC **"));
        System.out.println("Tree height (levels): " + bst.height());
        System.out.println("Leaves: " + bst.countLeaves());
        Product min = bst.findMin();
        Product max = bst.findMax();
        System.out.println("Min price: " + (min == null ? "N/A" : String.valueOf(min.getPrice())));
        System.out.println("Max price: " + (max == null ? "N/A" : String.valueOf(max.getPrice())));
        System.out.println("Cart lines: " + cart.count());
        System.out.println("Pending orders: " + orders.count());
        System.out.println("History count: " + history.count());
        System.out.println("Next product ID: " + ids.peekNextProductId());
        System.out.println("Next order ID: " + ids.peekNextOrderId());
    }

    public void displayTree() { bst.display(); }
    public void displayStats() { bst.displayStats(); }

    // Small delegates added so Main only ever talks to StoreService (the PDF's menu needs them):
    public void displayHashTable() { hash.display(); }
    public void displayQueue() { orders.display(); }
}
