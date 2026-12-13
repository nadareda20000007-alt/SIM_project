/** A placed order: an ID plus an array of OrderItem snapshots. */
public class Order {
    private int orderId;
    private OrderItem[] items;
    private int itemCount;

    public Order(int orderId, OrderItem[] items) {
        this.orderId = orderId;
        this.items = items;
        this.itemCount = items.length;
    }

    public int getOrderId() { return orderId; }
    public int getItemCount() { return itemCount; }

    /** Returns null if the index is out of range. */
    public OrderItem getItem(int index) {
        if (index < 0 || index >= itemCount) return null;
        return items[index];
    }

    public int getTotal() {
        int total = 0;
        for (int i = 0; i < itemCount; i++) total += items[i].getSubtotal();
        return total;
    }

    public boolean containsProduct(int productId) {
        for (int i = 0; i < itemCount; i++) {
            if (items[i].getProductId() == productId) return true;
        }
        return false;
    }

    public void printReceipt() {
        System.out.println("===== RECEIPT - Order #" + orderId + " =====");
        for (int i = 0; i < itemCount; i++) {
            OrderItem it = items[i];
            System.out.println(it.getName() + " x " + it.getQuantity() + " @ " + it.getUnitPrice()
                    + " = " + it.getSubtotal());
        }
        System.out.println("TOTAL: " + getTotal() + " EGP");
    }
}
