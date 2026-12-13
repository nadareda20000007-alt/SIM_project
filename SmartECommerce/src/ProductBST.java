/**
 * Binary search tree of products. Key = (price, productId): price first, ID second.
 * Smaller key goes LEFT. Every method that orders nodes uses compare().
 * Written by P2 (core), P3 (delete + traversals), P4 (advanced queries), P5 (display).
 */
public class ProductBST {
    private static final String INDENT = "      "; // used by display()

    private BSTNode root;
    private int size;

    /** TEST HOOK (P4): how many nodes the last topK / range call entered. Not used by the store. */
    int visitCount;

    // =====================================================================
    //                              P2 : CORE
    // =====================================================================

    /** The ONE comparison rule. Negative => a goes left of b; positive => right; 0 => same key. */
    int compare(Product a, Product b) {
        if (a.getPrice() != b.getPrice()) {
            return a.getPrice() < b.getPrice() ? -1 : 1;
        }
        if (a.getProductId() != b.getProductId()) {
            return a.getProductId() < b.getProductId() ? -1 : 1;
        }
        return 0;
    }

    /** Iterative insert. A product whose key is already in the tree is ignored (IDs are unique, so never happens). */
    public void insert(Product p) {
        if (p == null) return;
        BSTNode node = new BSTNode(p);
        if (root == null) {
            root = node;
            size++;
            return;
        }
        BSTNode current = root;
        while (true) {
            int c = compare(p, current.product);
            if (c == 0) return;
            if (c < 0) {
                if (current.left == null) { current.left = node; size++; return; }
                current = current.left;
            } else {
                if (current.right == null) { current.right = node; size++; return; }
                current = current.right;
            }
        }
    }

    /** ALL products with exactly this price, ascending by ID. Never null. */
    public Product[] searchPrice(int price) {
        return rangeArray(price, price);
    }

    public Product findMin() {
        if (root == null) return null;
        BSTNode n = root;
        while (n.left != null) n = n.left;
        return n.product;
    }

    public Product findMax() {
        if (root == null) return null;
        BSTNode n = root;
        while (n.right != null) n = n.right;
        return n.product;
    }

    public int size() { return size; }

    /** Height in levels: empty = 0, single node = 1. */
    public int height() { return height(root); }

    private int height(BSTNode n) {
        if (n == null) return 0;
        int l = height(n.left);
        int r = height(n.right);
        return 1 + (l > r ? l : r);
    }

    public int countLeaves() { return countLeaves(root); }

    private int countLeaves(BSTNode n) {
        if (n == null) return 0;
        if (n.left == null && n.right == null) return 1;
        return countLeaves(n.left) + countLeaves(n.right);
    }

    public boolean isEmpty() { return root == null; }

    /** Package-visible, for display and tests. */
    BSTNode getRoot() { return root; }

    // =====================================================================
    //                    P3 : DELETE AND TRAVERSALS
    // =====================================================================

    /** Deletes the node with key (p.price, p.productId). Pass the product BEFORE any price change. */
    public boolean delete(Product p) {
        if (p == null || root == null) return false;
        int before = size;
        root = deleteNode(root, p);
        return size < before;
    }

    /** Recursive helper. Handles: leaf, one child, two children. size is decremented exactly once. */
    BSTNode deleteNode(BSTNode node, Product p) {
        if (node == null) return null;               // not found: nothing changes
        int c = compare(p, node.product);
        if (c < 0) {
            node.left = deleteNode(node.left, p);
        } else if (c > 0) {
            node.right = deleteNode(node.right, p);
        } else {
            if (node.left == null && node.right == null) {   // case 1: leaf
                size--;
                return null;
            }
            if (node.left == null) { size--; return node.right; }   // case 2: one child
            if (node.right == null) { size--; return node.left; }
            // case 3: two children -> copy inorder successor (min of right subtree) here,
            // then delete the successor from the right subtree (that call does the size--).
            BSTNode successor = node.right;
            while (successor.left != null) successor = successor.left;
            node.product = successor.product;
            node.right = deleteNode(node.right, successor.product);
        }
        return node;
    }

    /** Ascending by price (then ID). */
    public void inorder() { inorder(root); }
    private void inorder(BSTNode n) {
        if (n == null) return;
        inorder(n.left);
        System.out.println(n.product);
        inorder(n.right);
    }

    public void preorder() { preorder(root); }
    private void preorder(BSTNode n) {
        if (n == null) return;
        System.out.println(n.product);
        preorder(n.left);
        preorder(n.right);
    }

    public void postorder() { postorder(root); }
    private void postorder(BSTNode n) {
        if (n == null) return;
        postorder(n.left);
        postorder(n.right);
        System.out.println(n.product);
    }

    /** Descending by price: right, node, left. */
    public void inorderDescending() { inorderDescending(root); }
    private void inorderDescending(BSTNode n) {
        if (n == null) return;
        inorderDescending(n.right);
        System.out.println(n.product);
        inorderDescending(n.left);
    }

    // =====================================================================
    //                     P4 : ADVANCED QUERIES
    // =====================================================================

    /** Both limits inclusive, ascending. Empty array if min > max. Never null. */
    public Product[] searchRange(int min, int max) {
        return rangeArray(min, max);
    }

    /** Two passes: count the matches, allocate an exact-size array, fill it. (Shared by searchPrice.) */
    private Product[] rangeArray(int min, int max) {
        visitCount = 0;
        if (min > max) return new Product[0];
        int n = collectRange(root, min, max, null, 0);
        Product[] result = new Product[n];
        visitCount = 0;
        collectRange(root, min, max, result, 0);
        return result;
    }

    /**
     * In-order walk that skips branches. Go left only if node.price >= min (equal prices with a
     * smaller ID may sit on the left); go right only if node.price <= max (equal prices with a
     * larger ID may sit on the right). If out == null it only counts. Returns the new fill position.
     */
    private int collectRange(BSTNode n, int min, int max, Product[] out, int pos) {
        if (n == null) return pos;
        visitCount++;
        int price = n.product.getPrice();
        if (price >= min) pos = collectRange(n.left, min, max, out, pos);
        if (price >= min && price <= max) {
            if (out != null) out[pos] = n.product;
            pos++;
        }
        if (price <= max) pos = collectRange(n.right, min, max, out, pos);
        return pos;
    }

    /**
     * Product whose price is closest to budget. Tie: lower price, then lower ID. null if empty.
     * Walk down once, remembering the biggest price <= budget (floor) and the smallest price >= budget
     * (ceiling). Pick the nearer price (a tie goes to the floor = lower price), then find the lowest ID
     * with that price.
     */
    public Product findClosest(int budget) {
        if (root == null) return null;
        boolean hasFloor = false, hasCeil = false;
        int floor = 0, ceil = 0;
        BSTNode n = root;
        while (n != null) {
            int price = n.product.getPrice();
            if (price == budget) return lowestIdWithPrice(budget);
            if (price < budget) { floor = price; hasFloor = true; n = n.right; }
            else                { ceil = price;  hasCeil = true;  n = n.left; }
        }
        int chosen;
        if (!hasFloor) chosen = ceil;
        else if (!hasCeil) chosen = floor;
        else chosen = (budget - floor <= ceil - budget) ? floor : ceil;
        return lowestIdWithPrice(chosen);
    }

    /** Smaller IDs of an equal price sit to the LEFT, so keep going left after every match. */
    private Product lowestIdWithPrice(int price) {
        Product best = null;
        BSTNode n = root;
        while (n != null) {
            int p = n.product.getPrice();
            if (p == price) { best = n.product; n = n.left; }
            else if (price < p) n = n.left;
            else n = n.right;
        }
        return best;
    }

    /** First K products in inorder. Stops as soon as K are collected. k <= 0 => empty array. */
    public Product[] topKCheapest(int k) {
        visitCount = 0;
        if (k <= 0 || root == null) return new Product[0];
        Product[] out = new Product[k < size ? k : size];   // exact size, never more than the catalog holds
        int[] filled = new int[1];
        fillAscending(root, out, filled);
        return out;
    }

    private void fillAscending(BSTNode n, Product[] out, int[] filled) {
        if (n == null || filled[0] >= out.length) return;   // early exit once K are collected
        visitCount++;
        fillAscending(n.left, out, filled);
        if (filled[0] < out.length) out[filled[0]++] = n.product;
        fillAscending(n.right, out, filled);
    }

    /** Same idea with reverse inorder (right, node, left). */
    public Product[] topKExpensive(int k) {
        visitCount = 0;
        if (k <= 0 || root == null) return new Product[0];
        Product[] out = new Product[k < size ? k : size];
        int[] filled = new int[1];
        fillDescending(root, out, filled);
        return out;
    }

    private void fillDescending(BSTNode n, Product[] out, int[] filled) {
        if (n == null || filled[0] >= out.length) return;
        visitCount++;
        fillDescending(n.right, out, filled);
        if (filled[0] < out.length) out[filled[0]++] = n.product;
        fillDescending(n.left, out, filled);
    }

    // =====================================================================
    //                          P5 : DISPLAY
    // =====================================================================

    /** Tree drawn sideways: right child on top, root on the left, left child at the bottom. */
    public void display() {
        if (root == null) {
            System.out.println("Tree is empty.");
            return;
        }
        displayNode(root, 0);
    }

    private void displayNode(BSTNode n, int depth) {
        if (n == null) return;
        displayNode(n.right, depth + 1);
        String line = "";
        for (int i = 0; i < depth; i++) line += INDENT;
        System.out.println(line + n.product.getPrice() + " (" + n.product.getProductId() + ")");
        displayNode(n.left, depth + 1);
    }

    public void displayStats() {
        System.out.println("Size: " + size);
        System.out.println("Height (levels): " + height());
        System.out.println("Leaves: " + countLeaves());
        Product min = findMin();
        Product max = findMax();
        System.out.println("Min price: " + (min == null ? "N/A" : String.valueOf(min.getPrice())));
        System.out.println("Max price: " + (max == null ? "N/A" : String.valueOf(max.getPrice())));
    }
}
