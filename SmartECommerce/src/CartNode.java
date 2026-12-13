/** One node of the cart's linked list. */
public class CartNode {
    CartItem item;
    CartNode next;

    public CartNode(CartItem item) {
        this.item = item;
    }
}
