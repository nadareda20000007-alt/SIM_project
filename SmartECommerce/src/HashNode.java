/** One link in a hash bucket's chain. */
public class HashNode {
    Product product;
    HashNode next;

    public HashNode(Product product) {
        this.product = product;
    }
}
