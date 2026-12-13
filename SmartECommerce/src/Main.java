import java.util.Scanner;   // the only java.util class allowed (for keyboard input)

/** Console UI (P10). Reads input, calls StoreService, prints results. No business logic here. */
public class Main {
    static Scanner sc = new Scanner(System.in);
    static StoreService store = new StoreService();

    public static void main(String[] args) {
        while (true) {
            System.out.println("\n=== SMART E-COMMERCE ===");
            System.out.println("1) Admin");
            System.out.println("2) Customer");
            System.out.println("0) Exit");
            int choice = readInt("Choose: ");
            switch (choice) {
                case 1: adminMenu(); break;
                case 2: customerMenu(); break;
                case 0: System.out.println("Goodbye."); return;
                default: System.out.println("Invalid choice.");
            }
        }
    }

    // ---------------------------------------------------------------- menus

    static void adminMenu() {
        while (true) {
            System.out.println("\n--- ADMIN ---");
            System.out.println("1) Add product");
            System.out.println("2) Remove product");
            System.out.println("3) Update price");
            System.out.println("4) Update stock");
            System.out.println("5) Display tree");
            System.out.println("6) Tree statistics");
            System.out.println("7) Process next order");
            System.out.println("8) Dashboard");
            System.out.println("9) Display hash table");
            System.out.println("10) Display order queue");
            System.out.println("0) Back");
            switch (readInt("Choose: ")) {
                case 1: {
                    String name = readText("Name: ");
                    String category = readText("Category: ");
                    int price = readInt("Price: ");
                    int stock = readInt("Stock: ");
                    Product p = store.addProduct(name, category, price, stock);
                    if (p == null) System.out.println("Cannot add: price must be > 0 and stock must be >= 0.");
                    else System.out.println("Added: " + p);
                    break;
                }
                case 2: {
                    int code = store.removeProduct(readInt("Product ID: "));
                    System.out.println(code == Constants.OK ? "Product removed." : message(code, "remove"));
                    break;
                }
                case 3: {
                    int id = readInt("Product ID: ");
                    int price = readInt("New price: ");
                    int code = store.updatePrice(id, price);
                    System.out.println(code == Constants.OK ? "Price updated." : message(code, "update"));
                    break;
                }
                case 4: {
                    int id = readInt("Product ID: ");
                    int stock = readInt("New stock: ");
                    int code = store.updateStock(id, stock);
                    System.out.println(code == Constants.OK ? "Stock updated." : message(code, "update"));
                    break;
                }
                case 5: store.displayTree(); break;
                case 6: store.displayStats(); break;
                case 7: {
                    Order o = store.processNextOrder();
                    if (o == null) System.out.println("No pending orders.");
                    else o.printReceipt();
                    break;
                }
                case 8: store.dashboard(); break;
                case 9: store.displayHashTable(); break;
                case 10: store.displayQueue(); break;
                case 0: return;
                default: System.out.println("Invalid choice.");
            }
        }
    }

    static void customerMenu() {
        while (true) {
            System.out.println("\n--- CUSTOMER ---");
            System.out.println("1) Browse ascending");
            System.out.println("2) Browse descending");
            System.out.println("3) Search by ID");
            System.out.println("4) Search by exact price");
            System.out.println("5) Filter by price range");
            System.out.println("6) Closest to my budget");
            System.out.println("7) K cheapest");
            System.out.println("8) K most expensive");
            System.out.println("9) Add to cart");
            System.out.println("10) Remove from cart");
            System.out.println("11) View cart");
            System.out.println("12) Place order");
            System.out.println("13) Recently viewed");
            System.out.println("0) Back");
            switch (readInt("Choose: ")) {
                case 1: store.browseAscending(); break;
                case 2: store.browseDescending(); break;
                case 3: {
                    Product p = store.searchById(readInt("Product ID: "));
                    System.out.println(p == null ? "No products found." : p.toString());
                    break;
                }
                case 4: printProducts(store.searchByPrice(readPositiveInt("Price: "))); break;
                case 5: {
                    int min = readNonNegativeInt("Min price: ");
                    int max = readNonNegativeInt("Max price: ");
                    printProducts(store.filterByRange(min, max));
                    break;
                }
                case 6: {
                    Product p = store.recommendClosest(readPositiveInt("Your budget: "));
                    System.out.println(p == null ? "No products found." : p.toString());
                    break;
                }
                case 7: printProducts(store.recommendCheapest(readPositiveInt("K: "))); break;
                case 8: printProducts(store.recommendExpensive(readPositiveInt("K: "))); break;
                case 9: {
                    int id = readInt("Product ID: ");
                    int qty = readPositiveInt("Quantity: ");
                    int code = store.addToCart(id, qty);
                    System.out.println(code == Constants.OK ? "Added to cart." : message(code, "add to cart"));
                    break;
                }
                case 10: {
                    int code = store.removeFromCart(readInt("Product ID: "));
                    System.out.println(code == Constants.OK ? "Removed from cart." : message(code, "remove from cart"));
                    break;
                }
                case 11: store.displayCart(); break;
                case 12: {
                    int code = store.checkout();
                    if (code == Constants.OK) System.out.println("Order placed! Order ID: " + store.getLastOrderId());
                    else System.out.println(message(code, "place order"));
                    break;
                }
                case 13: store.displayRecentlyViewed(); break;
                case 0: return;
                default: System.out.println("Invalid choice.");
            }
        }
    }

    // ---------------------------------------------------------------- helpers

    /** Reads a whole line and converts it. Re-asks on letters. Always nextLine(), never nextInt(). */
    static int readInt(String prompt) {
        while (true) {
            System.out.print(prompt);
            String line = sc.nextLine().trim();
            try {
                return Integer.parseInt(line);
            } catch (NumberFormatException e) {
                System.out.println("Please enter a whole number.");
            }
        }
    }

    static int readPositiveInt(String prompt) {
        while (true) {
            int v = readInt(prompt);
            if (v > 0) return v;
            System.out.println("Please enter a number greater than 0.");
        }
    }

    static int readNonNegativeInt(String prompt) {
        while (true) {
            int v = readInt(prompt);
            if (v >= 0) return v;
            System.out.println("Please enter 0 or more.");
        }
    }

    static String readText(String prompt) {
        while (true) {
            System.out.print(prompt);
            String line = sc.nextLine().trim();
            if (line.length() > 0) return line;
            System.out.println("This cannot be empty.");
        }
    }

    static void printProducts(Product[] list) {
        if (list.length == 0) {
            System.out.println("No products found.");
            return;
        }
        for (int i = 0; i < list.length; i++) System.out.println(list[i]);
    }

    /** Turns a result code into a readable message. action = what the user was trying to do. */
    static String message(int code, String action) {
        switch (code) {
            case Constants.ERR_NOT_FOUND:          return "Cannot " + action + ": product not found.";
            case Constants.ERR_IN_CART:            return "Cannot " + action + ": product is in the cart.";
            case Constants.ERR_IN_PENDING_ORDER:   return "Cannot " + action + ": product is in a pending order.";
            case Constants.ERR_INSUFFICIENT_STOCK: return "Cannot " + action + ": not enough stock.";
            case Constants.ERR_INVALID_VALUE:      return "Cannot " + action + ": invalid value.";
            case Constants.ERR_CART_EMPTY:         return "Cannot " + action + ": the cart is empty.";
            case Constants.ERR_QUEUE_FULL:         return "Cannot " + action + ": the order queue is full.";
            case Constants.ERR_QUEUE_EMPTY:        return "Cannot " + action + ": no pending orders.";
            default:                               return "Unknown error (" + code + ").";
        }
    }
}
