/** All fixed numbers of the project live here (rule 6). Nobody else writes 5, 10, 11, 1001 or 5001. */
public class Constants {
    public static final int FIRST_PRODUCT_ID = 1001;
    public static final int FIRST_ORDER_ID = 5001;
    public static final int ORDER_QUEUE_CAPACITY = 5;
    public static final int HISTORY_CAPACITY = 10;
    public static final int HASH_BUCKETS = 11;

    // Result codes used by StoreService (so the UI can print the right message)
    public static final int OK = 0;
    public static final int ERR_NOT_FOUND = 1;
    public static final int ERR_IN_CART = 2;
    public static final int ERR_IN_PENDING_ORDER = 3;
    public static final int ERR_INSUFFICIENT_STOCK = 4;
    public static final int ERR_INVALID_VALUE = 5;
    public static final int ERR_CART_EMPTY = 6;
    public static final int ERR_QUEUE_FULL = 7;
    public static final int ERR_QUEUE_EMPTY = 8;

    // Addition (not in the PDF's list): the "nothing here" value returned by RecentStack
    // pop/peek/getAt. The PDF suggests -1 for an empty stack; this names it instead of a magic number.
    public static final int NO_ID = -1;
}
