/** Hands out product and order IDs. Counters only go up, so an ID is never reused. */
public class IdGenerator {
    private int nextProductId = Constants.FIRST_PRODUCT_ID;
    private int nextOrderId = Constants.FIRST_ORDER_ID;

    /** Returns the current ID, then increments. */
    public int nextProductId() { return nextProductId++; }
    public int nextOrderId() { return nextOrderId++; }

    /** For the dashboard: show the next ID WITHOUT consuming it. */
    public int peekNextProductId() { return nextProductId; }
    public int peekNextOrderId() { return nextOrderId; }
}
