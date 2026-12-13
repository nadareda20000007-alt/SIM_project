/** Circular array queue of pending orders (capacity = Constants.ORDER_QUEUE_CAPACITY). Oldest is processed first (FIFO). */
public class OrderQueue {
    private Order[] data = new Order[Constants.ORDER_QUEUE_CAPACITY];
    private int front = 0;                       // index of the oldest order
    private int rear = Constants.ORDER_QUEUE_CAPACITY - 1;   // index of the newest order (first enqueue moves it to 0)
    private int count = 0;

    /** Returns false if full. */
    public boolean enqueue(Order o) {
        if (isFull()) return false;
        rear = (rear + 1) % data.length;
        data[rear] = o;
        count++;
        return true;
    }

    /** Returns null if empty. */
    public Order dequeue() {
        if (isEmpty()) return null;
        Order o = data[front];
        data[front] = null;                      // null out the old slot
        front = (front + 1) % data.length;
        count--;
        return o;
    }

    public Order peek() { return isEmpty() ? null : data[front]; }

    public boolean isFull() { return count == data.length; }
    public boolean isEmpty() { return count == 0; }

    /** True if any pending order contains this product (loops from front for count steps, with wrap-around). */
    public boolean containsProduct(int productId) {
        for (int i = 0; i < count; i++) {
            if (data[(front + i) % data.length].containsProduct(productId)) return true;
        }
        return false;
    }

    public int count() { return count; }

    public void display() {
        if (isEmpty()) {
            System.out.println("No pending orders.");
            return;
        }
        for (int i = 0; i < count; i++) {
            Order o = data[(front + i) % data.length];
            System.out.println("Order #" + o.getOrderId() + " | items: " + o.getItemCount() + " | total: " + o.getTotal() + " EGP");
        }
    }
}
