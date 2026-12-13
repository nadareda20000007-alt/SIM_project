/** Hash table (productId -> Product), 11 buckets, separate chaining. Stores the SAME Product objects as the BST. */
public class ProductHashTable {
    private HashNode[] table = new HashNode[Constants.HASH_BUCKETS];
    private int count;

    public int hash(int productId) {
        return productId % Constants.HASH_BUCKETS;
    }

    /** Adds at the head of the bucket's chain. */
    public void insert(Product p) {
        int b = hash(p.getProductId());
        HashNode node = new HashNode(p);
        node.next = table[b];
        table[b] = node;
        count++;
    }

    /** Returns the product or null. */
    public Product search(int productId) {
        HashNode n = table[hash(productId)];
        while (n != null) {
            if (n.product.getProductId() == productId) return n.product;
            n = n.next;
        }
        return null;
    }

    /** Removes from the chain (head, middle or tail). Returns false if absent. */
    public boolean remove(int productId) {
        int b = hash(productId);
        HashNode prev = null;
        HashNode n = table[b];
        while (n != null) {
            if (n.product.getProductId() == productId) {
                if (prev == null) table[b] = n.next;   // removing the head
                else prev.next = n.next;               // removing middle / tail
                count--;
                return true;
            }
            prev = n;
            n = n.next;
        }
        return false;
    }

    public boolean contains(int productId) { return search(productId) != null; }

    public int count() { return count; }

    public void display() {
        for (int i = 0; i < table.length; i++) {
            String line = "Bucket " + i + ": ";
            HashNode n = table[i];
            while (n != null) {
                line += "[" + n.product.getProductId() + "] -> ";
                n = n.next;
            }
            System.out.println(line + "null");
        }
    }
}
