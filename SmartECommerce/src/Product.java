/** One product. The BST and the hash table both store THE SAME Product object (never a copy). */
public class Product {
    private int productId;
    private String name;
    private String category;
    private int price;
    private int stock;

    public Product(int id, String name, String category, int price, int stock) {
        this.productId = id;
        this.name = name;
        this.category = category;
        this.price = price;
        this.stock = stock;
    }

    public int getProductId() { return productId; }
    public String getName() { return name; }
    public String getCategory() { return category; }
    public int getPrice() { return price; }
    public int getStock() { return stock; }

    /**
     * DANGER: the BST sorts by price. Changing the price of a product that is still inside the
     * BST breaks the tree. Only StoreService.updatePrice may call this, AFTER bst.delete(product)
     * and BEFORE bst.insert(product).
     */
    public void setPrice(int price) { this.price = price; }

    /** StoreService validates that stock is never negative before calling this. */
    public void setStock(int stock) { this.stock = stock; }

    /** Returns false and changes nothing if qty > stock. */
    public boolean reduceStock(int qty) {
        if (qty < 0 || qty > stock) return false;
        stock -= qty;
        return true;
    }

    public boolean isOutOfStock() { return stock == 0; }

    @Override
    public String toString() {
        String s = "[" + productId + "] " + name + " | " + category + " | " + price + " EGP | stock: " + stock;
        if (isOutOfStock()) s += " ** OUT OF STOCK **";
        return s;
    }
}
