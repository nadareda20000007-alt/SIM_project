/** The single active cart, a singly linked list of CartItem lines. Stock checks are done by StoreService. */
public class ShoppingCart {
    private CartNode head;
    private int count;   // number of DISTINCT lines (not the sum of quantities)

    /** Same product again => increase quantity; otherwise append a new node at the end. */
    public void addItem(int productId, int quantity) {
        CartNode n = head;
        CartNode last = null;
        while (n != null) {
            if (n.item.getProductId() == productId) {
                n.item.addQuantity(quantity);
                return;
            }
            last = n;
            n = n.next;
        }
        CartNode node = new CartNode(new CartItem(productId, quantity));
        if (last == null) head = node;
        else last.next = node;
        count++;
    }

    /** Removes the whole line. Returns false if absent. */
    public boolean removeItem(int productId) {
        CartNode prev = null;
        CartNode n = head;
        while (n != null) {
            if (n.item.getProductId() == productId) {
                if (prev == null) head = n.next;   // head
                else prev.next = n.next;           // middle / last
                count--;
                return true;
            }
            prev = n;
            n = n.next;
        }
        return false;
    }

    public boolean contains(int productId) {
        CartNode n = head;
        while (n != null) {
            if (n.item.getProductId() == productId) return true;
            n = n.next;
        }
        return false;
    }

    /** 0 if absent. */
    public int getQuantity(int productId) {
        CartNode n = head;
        while (n != null) {
            if (n.item.getProductId() == productId) return n.item.getQuantity();
            n = n.next;
        }
        return 0;
    }

    /** For iteration by StoreService. null if the index is out of range. */
    public CartItem getItemAt(int index) {
        if (index < 0 || index >= count) return null;
        CartNode n = head;
        for (int i = 0; i < index; i++) n = n.next;
        return n.item;
    }

    public boolean isEmpty() { return head == null; }

    public void clear() {
        head = null;
        count = 0;
    }

    public int count() { return count; }

    /** Looks names and current prices up in the hash table. */
    public void display(ProductHashTable products) {
        if (isEmpty()) {
            System.out.println("Cart is empty.");
            return;
        }
        int total = 0;
        CartNode n = head;
        while (n != null) {
            Product p = products.search(n.item.getProductId());
            if (p == null) {
                System.out.println("[" + n.item.getProductId() + "] (product no longer exists) x " + n.item.getQuantity());
            } else {
                int line = p.getPrice() * n.item.getQuantity();
                total += line;
                System.out.println(p.getName() + " x " + n.item.getQuantity() + " @ " + p.getPrice() + " = " + line);
            }
            n = n.next;
        }
        System.out.println("Cart total: " + total + " EGP");
    }
}
