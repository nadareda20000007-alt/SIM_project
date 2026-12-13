/** Stack of recently viewed product IDs (capacity = Constants.HISTORY_CAPACITY). */
public class RecentStack {
    private int[] data = new int[Constants.HISTORY_CAPACITY];
    private int top = 0;   // number of elements

    /** If the stack is full, clear it completely first, then push. */
    public void push(int productId) {
        if (isFull()) clear();
        data[top++] = productId;
    }

    /** Returns Constants.NO_ID (-1) if empty. */
    public int pop() {
        if (isEmpty()) return Constants.NO_ID;
        return data[--top];
    }

    /** Returns Constants.NO_ID (-1) if empty. */
    public int peek() {
        if (isEmpty()) return Constants.NO_ID;
        return data[top - 1];
    }

    /** 0 = most recent. Returns Constants.NO_ID (-1) if out of range. */
    public int getAt(int indexFromTop) {
        if (indexFromTop < 0 || indexFromTop >= top) return Constants.NO_ID;
        return data[top - 1 - indexFromTop];
    }

    public boolean isFull() { return top == data.length; }
    public boolean isEmpty() { return top == 0; }
    public void clear() { top = 0; }
    public int count() { return top; }

    /** Raw IDs, most recent first. */
    public void display() {
        if (isEmpty()) {
            System.out.println("History is empty.");
            return;
        }
        String line = "";
        for (int i = 0; i < top; i++) {
            if (i > 0) line += ", ";
            line += getAt(i);
        }
        System.out.println(line);
    }
}
