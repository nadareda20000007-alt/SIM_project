/** Snapshot of a cart line taken at checkout, so later price changes do not affect the order. */
public class OrderItem {
    private int productId;
    private String name;
    private int quantity;
    private int unitPrice;

    public OrderItem(int productId, String name, int quantity, int unitPrice) {
        this.productId = productId;
        this.name = name;
        this.quantity = quantity;
        this.unitPrice = unitPrice;
    }

    public int getProductId() { return productId; }
    public String getName() { return name; }
    public int getQuantity() { return quantity; }
    public int getUnitPrice() { return unitPrice; }
    public int getSubtotal() { return quantity * unitPrice; }
}
