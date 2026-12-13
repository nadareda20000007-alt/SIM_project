/** One node of the price tree: a product reference plus left and right children. */
public class BSTNode {
    Product product;
    BSTNode left;
    BSTNode right;

    public BSTNode(Product p) {
        this.product = p;
    }
}
