# Smart E-Commerce System (Java, console)

A small online store that runs in the console. **Admin** manages products and orders; **Customer** browses, searches, fills a cart and places orders.
The goal of the project: build 5 data structures **by hand** (no `ArrayList`, `HashMap`, `Stack`, `Queue`, `TreeMap`... only arrays and nodes).

---------------------------------------------------------------------

## 1. Folder structure

```
SmartECommerce/
├── README.md                 <- this file
├── run.sh                    <- compile + run helper
└── src/                      <- 18 classes, one per file (exactly the PDF's class map)
    ├── Constants.java        P1   all fixed numbers + result codes
    ├── Product.java          P1   model
    ├── CartItem.java         P1   model
    ├── OrderItem.java        P1   model (price snapshot)
    ├── Order.java            P1   model
    ├── IdGenerator.java      P1   1001.. / 5001.. counters
    ├── BSTNode.java          P2   tree node
    ├── ProductBST.java       P2+P3+P4+P5  the tree
    ├── BSTTest.java          P5   tree tests
    ├── HashNode.java         P6   chain node
    ├── ProductHashTable.java P6   hash table
    ├── CartNode.java         P7   list node
    ├── ShoppingCart.java     P7   linked-list cart
    ├── OrderQueue.java       P8   circular queue (5)
    ├── RecentStack.java      P8   stack (10)
    ├── StoreService.java     P9   all business rules
    ├── Main.java             P10  menus / input / output
    └── StoreTest.java        P10  12 scripted scenarios
```

**Run it** (Java 8+; tested with Java 21):

```bash
cd SmartECommerce
mkdir -p out && javac -d out src/*.java
java -cp out Main        # the store
java -cp out BSTTest     # tree tests
java -cp out StoreTest   # 12 scenarios
```

---------------------------------------------------------------------

## 2. The big idea in plain words

Think of a shop:

| Real life | Data structure | Why this one |
|---|---|---|
| The **price-sorted catalogue** on the wall | **BST** (binary search tree) | Gives cheapest, most expensive, "between 100 and 200", "closest to my budget" without checking every product |
| The **index card box** "find product #1012" | **Hash table** (11 buckets) | Jumps straight to the product by ID |
| The customer's **basket** | **Linked list** | Grows one item at a time, easy to add/remove anywhere |
| The **line of waiting orders** (max 5) | **Circular queue** | First come, first served |
| "What did I look at lately?" (max 10) | **Stack** | Newest on top |

**The most important rule:** the BST and the hash table point to the **same `Product` objects** (not copies), and must always contain the same products.

```
            ┌────────────── ONE Product object ──────────────┐
            │  [1002] Pen | Office | 300 EGP | stock: 4      │
            └──────────▲───────────────────────▲─────────────┘
                       │ same reference         │ same reference
                 BST node (sorted by price)   Hash chain node (found by ID)
```

---------------------------------------------------------------------

## 3. The five data structures, drawn

### 3.1 BST — key is (price, productId)

Smaller key → left. Equal prices are separated by ID, so **no product is ever lost**.

Insert prices 500, 300, 700, 300 (IDs 1001, 1002, 1003, 1004):

```
            500 (1001)                 Rule used by compare(a, b):
           /          \                  1) lower price goes left
     300 (1002)     700 (1003)           2) same price -> lower ID goes left
          \
        300 (1004)   <- same price as 1002, bigger ID -> goes RIGHT of it
```

`searchPrice(300)` must return **both** 300s, because equal prices can sit on either side of a node.

Sideways picture produced by `display()` (largest on top, root on the left):

```
            800 (7)
      700 (3)
            600 (6)
500 (1)
            400 (5)
      300 (2)
            200 (4)
```

(This is real output from `BSTTest`.)

### 3.2 Hash table — `id % 11`, separate chaining

```
Bucket 0: [1023] -> [1012] -> [1001] -> null    <- 1001, 1012, 1023 all give 0 (collision, chained)
Bucket 1: [1002] -> null
Bucket 2: null
...
Bucket 10: null
```

### 3.3 Cart — singly linked list

```
head → [1001 x5] → [1004 x1] → [1009 x2] → null
Adding product 1001 again with qty 3 does NOT add a node; it makes the first node x8.
```

### 3.4 Circular queue — capacity 5

```
index:      0     1     2     3     4
data:    [ O6 ] [ O7 ] [ O3 ] [ O4 ] [ O5 ]
                          ^front          ^rear wraps with (rear+1) % 5
Enqueue 5, dequeue 2, enqueue 2 more -> the new orders reuse slots 0 and 1.
```

### 3.5 Stack — capacity 10 (a special rule!)

```
push 1..10  -> [10,9,8,...,1]  (full)
push 11     -> stack is CLEARED first, then 11 is pushed -> [11]   (not "drop the oldest")
```

---------------------------------------------------------------------

## 4. Class diagrams

(Three smaller diagrams instead of one overcrowded one. `+` = public, no sign = package-visible.)

### 4.1 Models and constants (Person 1)

```mermaid
classDiagram
    class Constants {
        +int FIRST_PRODUCT_ID = 1001
        +int FIRST_ORDER_ID = 5001
        +int ORDER_QUEUE_CAPACITY = 5
        +int HISTORY_CAPACITY = 10
        +int HASH_BUCKETS = 11
        +int OK .. ERR_QUEUE_EMPTY
        +int NO_ID = -1
    }
    class Product {
        -int productId
        -String name
        -String category
        -int price
        -int stock
        +getProductId() int
        +getName() String
        +getCategory() String
        +getPrice() int
        +getStock() int
        +setPrice(int)
        +setStock(int)
        +reduceStock(int) boolean
        +isOutOfStock() boolean
        +toString() String
    }
    class CartItem {
        -int productId
        -int quantity
        +getProductId() int
        +getQuantity() int
        +setQuantity(int)
        +addQuantity(int)
    }
    class OrderItem {
        -int productId
        -String name
        -int quantity
        -int unitPrice
        +getSubtotal() int
    }
    class Order {
        -int orderId
        -OrderItem[] items
        -int itemCount
        +getOrderId() int
        +getItem(int) OrderItem
        +getItemCount() int
        +getTotal() int
        +containsProduct(int) boolean
        +printReceipt()
    }
    class IdGenerator {
        -int nextProductId
        -int nextOrderId
        +nextProductId() int
        +nextOrderId() int
        +peekNextProductId() int
        +peekNextOrderId() int
    }
    Order "1" *-- "1..*" OrderItem : snapshot lines
    IdGenerator ..> Constants : starts from
```

### 4.2 The five data structures (Persons 2–8)

```mermaid
classDiagram
    class BSTNode {
        Product product
        BSTNode left
        BSTNode right
    }
    class ProductBST {
        -BSTNode root
        -int size
        compare(Product, Product) int
        +insert(Product)
        +searchPrice(int) Product[]
        +findMin() Product
        +findMax() Product
        +size() int
        +height() int
        +countLeaves() int
        +isEmpty() boolean
        +delete(Product) boolean
        deleteNode(BSTNode, Product) BSTNode
        +inorder()
        +preorder()
        +postorder()
        +inorderDescending()
        +searchRange(int, int) Product[]
        +findClosest(int) Product
        +topKCheapest(int) Product[]
        +topKExpensive(int) Product[]
        +display()
        +displayStats()
    }
    class HashNode {
        Product product
        HashNode next
    }
    class ProductHashTable {
        -HashNode[] table
        -int count
        +hash(int) int
        +insert(Product)
        +search(int) Product
        +remove(int) boolean
        +contains(int) boolean
        +count() int
        +display()
    }
    class CartNode {
        CartItem item
        CartNode next
    }
    class ShoppingCart {
        -CartNode head
        -int count
        +addItem(int, int)
        +removeItem(int) boolean
        +contains(int) boolean
        +getQuantity(int) int
        +getItemAt(int) CartItem
        +isEmpty() boolean
        +clear()
        +count() int
        +display(ProductHashTable)
    }
    class OrderQueue {
        -Order[] data
        -int front
        -int rear
        -int count
        +enqueue(Order) boolean
        +dequeue() Order
        +peek() Order
        +isFull() boolean
        +isEmpty() boolean
        +containsProduct(int) boolean
        +count() int
        +display()
    }
    class RecentStack {
        -int[] data
        -int top
        +push(int)
        +pop() int
        +peek() int
        +getAt(int) int
        +isFull() boolean
        +isEmpty() boolean
        +clear()
        +count() int
        +display()
    }
    ProductBST "1" o-- "0..*" BSTNode : root and children
    BSTNode --> Product : same object
    ProductHashTable "1" o-- "0..*" HashNode : chains
    HashNode --> Product : same object
    ShoppingCart "1" o-- "0..*" CartNode
    CartNode --> CartItem
    OrderQueue "1" o-- "0..5" Order
    ShoppingCart ..> ProductHashTable : display() looks up names and prices
```

### 4.3 Service and UI (Persons 9–10)

```mermaid
classDiagram
    class StoreService {
        ProductBST bst
        ProductHashTable hash
        ShoppingCart cart
        OrderQueue orders
        RecentStack history
        IdGenerator ids
        -int lastOrderId
        +addProduct(String, String, int, int) Product
        +removeProduct(int) int
        +updatePrice(int, int) int
        +updateStock(int, int) int
        +browseAscending()
        +browseDescending()
        +searchById(int) Product
        +searchByPrice(int) Product[]
        +filterByRange(int, int) Product[]
        +recommendClosest(int) Product
        +recommendCheapest(int) Product[]
        +recommendExpensive(int) Product[]
        +displayRecentlyViewed()
        +addToCart(int, int) int
        +removeFromCart(int) int
        +displayCart()
        +checkout() int
        +getLastOrderId() int
        +processNextOrder() Order
        +dashboard()
        +displayTree()
        +displayStats()
        +displayHashTable()
        +displayQueue()
    }
    class Main {
        Scanner sc
        StoreService store
        main()
        adminMenu()
        customerMenu()
        readInt(String) int
        readPositiveInt(String) int
        readNonNegativeInt(String) int
        message(int, String) String
    }
    class StoreTest
    class BSTTest
    Main --> StoreService : only talks to this
    StoreTest --> StoreService
    BSTTest --> ProductBST
    StoreService --> ProductBST
    StoreService --> ProductHashTable
    StoreService --> ShoppingCart
    StoreService --> OrderQueue
    StoreService --> RecentStack
    StoreService --> IdGenerator
```

### 4.4 Who may call whom (dependency graph)

```mermaid
flowchart TD
    Main --> StoreService
    StoreService --> ProductBST
    StoreService --> ProductHashTable
    StoreService --> ShoppingCart
    StoreService --> OrderQueue
    StoreService --> RecentStack
    StoreService --> IdGenerator
    ProductBST --> Product
    ProductHashTable --> Product
    ShoppingCart --> CartItem
    OrderQueue --> Order
    Order --> OrderItem
    StoreService -. result codes .-> Constants
    Main -. messages .-> Constants
```

Hand-off order of the team (from the PDF):

```mermaid
flowchart LR
    P1[P1 models] --> P2[P2 BST core] --> P3[P3 delete+traversal] --> P4[P4 queries] --> P5[P5 display+tests]
    P1 --> P6[P6 hash]
    P1 --> P7[P7 cart]
    P1 --> P8[P8 queue+stack]
    P5 --> P9[P9 StoreService]
    P6 --> P9
    P7 --> P9
    P8 --> P9
    P9 --> P10[P10 Main + tests]
```

---------------------------------------------------------------------

## 5. Flowcharts of the important methods

### 5.1 `ProductBST.insert(p)`

```mermaid
flowchart TD
    A([insert p]) --> B{root is null?}
    B -- yes --> C[root = new node, size++] --> Z([done])
    B -- no --> D[current = root]
    D --> E{"compare(p, current) < 0 ?"}
    E -- "yes: p is smaller" --> F{current.left null?}
    F -- yes --> G[attach left, size++] --> Z
    F -- no --> H[current = current.left] --> E
    E -- "no: p is bigger" --> I{current.right null?}
    I -- yes --> J[attach right, size++] --> Z
    I -- no --> K[current = current.right] --> E
```
`compare` looks at **price first, then ID**. (A key equal to an existing one is ignored; this cannot happen because IDs are unique.)

### 5.2 `ProductBST.delete(p)` (three cases)

```mermaid
flowchart TD
    A([deleteNode node, p]) --> B{node null?}
    B -- yes --> N1([return null: not found])
    B -- no --> C{"compare(p, node)"}
    C -- "< 0" --> L[node.left = deleteNode left] --> R([return node])
    C -- "> 0" --> M[node.right = deleteNode right] --> R
    C -- "= 0 found" --> D{children?}
    D -- "none (leaf)" --> E[size--, return null]
    D -- "one child" --> F[size--, return that child]
    D -- "two children" --> G[successor = smallest node of right subtree]
    G --> H[copy successor.product into this node]
    H --> I[node.right = deleteNode right, successor.product<br/>this inner call does the single size--]
    I --> R
```

### 5.3 `searchRange(min, max)` and `searchPrice(price)`

```mermaid
flowchart TD
    A([visit node]) --> B{node null?}
    B -- yes --> Z([return])
    B -- no --> C{"node.price >= min ?"}
    C -- yes --> D[visit LEFT subtree]
    C -- no --> E[skip left: all smaller]
    D --> F{"min <= node.price <= max ?"}
    E --> F
    F -- yes --> G[record node]
    F -- no --> H
    G --> H{"node.price <= max ?"}
    H -- yes --> I[visit RIGHT subtree]
    H -- no --> J[skip right: all bigger]
```
Note the `>=` / `<=` (not `>` / `<`): equal prices with a smaller ID live on the left, with a bigger ID on the right. `searchPrice(p)` is simply `searchRange(p, p)`.

### 5.4 `findClosest(budget)`

```mermaid
flowchart TD
    A([start at root]) --> B{node null?}
    B -- no --> C{"node.price vs budget"}
    C -- equal --> X[return lowest ID with this price]
    C -- smaller --> D["floor = node.price, go right"] --> B
    C -- bigger --> E["ceil = node.price, go left"] --> B
    B -- yes --> F{which exist?}
    F -- "only floor" --> G[chosen = floor]
    F -- "only ceil" --> H[chosen = ceil]
    F -- both --> I{"budget-floor <= ceil-budget ?"}
    I -- "yes (tie goes to lower price)" --> G
    I -- no --> H
    G --> X
    H --> X
```
Example: prices 100, 200, 400 and budget 150 → floor 100, ceil 200, distances 50 and 50 → tie → **100**.

### 5.5 `topKCheapest(k)` (stops early)

```mermaid
flowchart TD
    A([k <= 0 or empty tree?]) -- yes --> E([return array of length 0])
    A -- no --> B[allocate array of size min k and size]
    B --> C([visit node])
    C --> D{"node null OR array already full?"}
    D -- yes --> Z([stop here])
    D -- no --> F[visit left]
    F --> G{array still not full?}
    G -- yes --> H[store node.product]
    G -- no --> I
    H --> I[visit right]
```
`topKExpensive` is the same with left and right swapped. The test shows only 6 of 31 nodes are visited for K = 3.

### 5.6 `StoreService.updatePrice` (order matters!)

```mermaid
flowchart TD
    A([updatePrice id, newPrice]) --> B{newPrice <= 0?}
    B -- yes --> X1([ERR_INVALID_VALUE])
    B -- no --> C[p = hash.search id]
    C --> D{p null?}
    D -- yes --> X2([ERR_NOT_FOUND])
    D -- no --> E["1) bst.delete(p)  — using the OLD price"]
    E --> F["2) p.setPrice(newPrice)"]
    F --> G["3) bst.insert(p)  — new position"]
    G --> H([OK])
```
Why: the tree finds the node using the price; if you change the price first, the tree can no longer find it. The hash needs no change (same object). Pending orders keep the old price because `OrderItem` is a snapshot.

### 5.7 `StoreService.removeProduct`

```mermaid
flowchart TD
    A([removeProduct id]) --> B[p = hash.search id]
    B --> C{p null?}
    C -- yes --> X1([ERR_NOT_FOUND])
    C -- no --> D{in cart?}
    D -- yes --> X2([ERR_IN_CART])
    D -- no --> E{in a pending order?}
    E -- yes --> X3([ERR_IN_PENDING_ORDER])
    E -- no --> F[bst.delete p]
    F --> G[hash.remove id]
    G --> H([OK])
```

### 5.8 `StoreService.addToCart`

```mermaid
flowchart TD
    A([addToCart id, qty]) --> B{qty <= 0?}
    B -- yes --> X1([ERR_INVALID_VALUE])
    B -- no --> C{product exists in hash?}
    C -- no --> X2([ERR_NOT_FOUND])
    C -- yes --> D{"already in cart + qty > stock ?"}
    D -- yes --> X3([ERR_INSUFFICIENT_STOCK])
    D -- no --> E[cart.addItem id, qty] --> F([OK])
```

### 5.9 `StoreService.checkout` (all-or-nothing)

```mermaid
flowchart TD
    A([checkout]) --> B{cart empty?}
    B -- yes --> X1([ERR_CART_EMPTY])
    B -- no --> C{queue full?}
    C -- yes --> X2([ERR_QUEUE_FULL])
    C -- no --> D[for EVERY cart line]
    D --> E{product exists?}
    E -- no --> X3([ERR_NOT_FOUND])
    E -- yes --> F{"quantity <= stock ?"}
    F -- no --> X4([ERR_INSUFFICIENT_STOCK])
    F -- yes --> G{more lines?}
    G -- yes --> D
    G -- no --> H["--- all checks passed: only NOW change things ---"]
    H --> I[build OrderItem array: name, qty, CURRENT price]
    I --> J["orderId = ids.nextOrderId()  (only now!)"]
    J --> K[reduce stock of each product — once]
    K --> L[orders.enqueue new Order]
    L --> M[cart.clear]
    M --> N[lastOrderId = orderId]
    N --> O([OK])
```
A failed checkout returns before the line marked "only NOW change things", so the cart, the stock, the queue and the order counter are untouched. (Verified by `StoreTest` scenario 8.)

### 5.10 `searchById` and the history stack

```mermaid
flowchart TD
    A([searchById id]) --> B[p = hash.search id]
    B --> C{p found?}
    C -- no --> X([return null — nothing pushed])
    C -- yes --> D{history full 10?}
    D -- yes --> E[history.clear]
    D -- no --> F
    E --> F[history.push id]
    F --> G([return p])
```
Only ID lookups push. Price search and recommendations never do.

### 5.11 Circular queue

```mermaid
flowchart LR
    subgraph enqueue
    E1{full?} -- yes --> E2([return false])
    E1 -- no --> E3["rear = (rear+1) % 5"] --> E4[data at rear = order, count++] --> E5([true])
    end
    subgraph dequeue
    D1{empty?} -- yes --> D2([return null])
    D1 -- no --> D3[take data at front, set slot to null] --> D4["front = (front+1) % 5, count--"] --> D5([return order])
    end
```

### 5.12 Sequence: a customer buys something

```mermaid
sequenceDiagram
    actor C as Customer
    participant M as Main (UI)
    participant S as StoreService
    participant H as HashTable
    participant K as ShoppingCart
    participant Q as OrderQueue
    C->>M: Add to cart (ID 1001, qty 2)
    M->>S: addToCart(1001, 2)
    S->>H: search(1001)
    H-->>S: Product
    S->>K: getQuantity(1001) / addItem(1001, 2)
    S-->>M: OK
    M-->>C: "Added to cart."
    C->>M: Place order
    M->>S: checkout()
    S->>H: search each cart line (validate only)
    S->>S: ids.nextOrderId() -> 5001
    S->>H: reduce stock (same Product objects as the BST)
    S->>Q: enqueue(Order 5001)
    S->>K: clear()
    S-->>M: OK  (getLastOrderId() = 5001)
    M-->>C: "Order placed! Order ID: 5001"
```

---------------------------------------------------------------------

## 6. How the pieces talk to each other (worked example)

1. Admin adds "Pen" (300 EGP, stock 5) → `StoreService.addProduct` asks `IdGenerator` for **1001**, creates **one** `Product`, inserts that same object into the BST and the hash table.
2. Customer searches ID 1001 → hash table finds it in bucket `1001 % 11 = 0` → the ID is pushed on the history stack.
3. Customer adds 2 Pens to the cart → `StoreService` checks the product exists (hash) and `0 + 2 <= 5` (stock) → `ShoppingCart.addItem`.
4. Customer places the order → all checks pass → `OrderItem("Pen", 2, 300)` is saved → order **5001** is queued → stock becomes 3 → cart is emptied.
5. Admin changes the price to 400 → BST delete (old key 300) → `setPrice(400)` → BST insert. Order 5001 still shows 300 per Pen.
6. Admin processes the next order → the oldest order leaves the queue and its receipt prints. **Stock is not reduced again.**

---------------------------------------------------------------------

## 7. Things in the PDFs that were unclear or inconsistent (and what I did)

The Word file is a short version of the same brief and does **not contradict** the PDF; the PDF adds signatures, error codes, and test lists. Points where the documents are silent or inconsistent:

| # | Issue | Decision |
|---|---|---|
| 1 | P10's Arabic example says "Customer → **8** (Add to cart)", but the PDF's own customer-menu list puts "add to cart" **9th** (after 8 browse/search/recommend items). | I followed the **list order**: add to cart = 9. Menu numbers are only UI; nothing else depends on them. |
| 2 | "Process next order: if null the UI prints 'no pending orders', else **print receipt**", but rule 7 says logic returns values and the UI prints. | `processNextOrder()` returns the `Order`; `Main` calls `order.printReceipt()` (the PDF's own `Order` method). |
| 3 | P8 says `pop`/`peek` on an empty stack "e.g., return -1", but rule 6 forbids magic numbers. | Added **one** constant, `Constants.NO_ID = -1`. This is the only addition to `Constants`. |
| 4 | Admin menu says "update (price **or** stock)" as one item. | Two menu items: "Update price" and "Update stock". |
| 5 | The admin menu needs "display hash table" and "display queue", but `StoreService`'s list has no such methods, and the UI must only talk to `StoreService`. | Added tiny delegates `displayHashTable()`, `displayQueue()`, plus `getLastOrderId()` (the PDF asks for "a getter"). |
| 6 | Traversals "print each product", but on an empty tree they print nothing, so the customer sees a blank screen. | `StoreService.browseAscending/Descending` print "No products in the catalog." when empty. |
| 7 | Which error wins when both the value and the product are bad (e.g. `updatePrice(unknownId, 0)`)? | The PDF lists "validate" first, so **value check first** (`ERR_INVALID_VALUE`), then `ERR_NOT_FOUND`. |
| 8 | `addToCart` with qty ≤ 0 has no listed code. | `ERR_INVALID_VALUE`. |
| 9 | `Product` setters: should they reject negative stock? | PDF says `StoreService` validates, so setters stay plain; `reduceStock` rejects negative amounts as a small extra guard. |
| 10 | P4 says "walk down the tree tracking the best candidate" for `findClosest`. | Same result, simpler to prove correct with equal prices: one walk finds the nearest lower and higher price, picks one (tie → lower), then finds the lowest ID with that price. Verified against brute force. |
| 11 | P2 describes `searchPrice` as its own method with pruning. | It calls the same pruned range walk (`min = max = price`). Same result. |
| 12 | `ProductBST` has `visitCount` (package-visible). | The PDF asks for a "temporary visit counter" to prove top-K visits only ~K nodes; I kept it as a test hook. |
| 13 | `StoreService` fields are package-visible (not private). | So `StoreTest` can check `bst.size() == hash.count()` as the PDF requires. |

---------------------------------------------------------------------

## 8. Verification — what was actually run

Compiled with the JDK 21 compiler with `-Xlint:all`: **no errors, no warnings**. (The `javac` launcher is not installed in my sandbox, so I invoked the same compiler as `java -m jdk.compiler/com.sun.tools.javac.Main`. The `run.sh` script itself was therefore not executed; it only wraps the `javac`/`java` commands from section 1.)

| Check | Result |
|---|---|
| `java BSTTest` | **51 / 51 PASS** (empty tree, skewed, hand-drawn heights/leaves, equal prices, all delete cases, range edges, closest ties, top-K early exit, plus a 600-step random insert/delete test comparing every query against a brute-force scan) |
| `java StoreTest` | **64 / 64 PASS** (the 12 scenarios of the PDF) |
| Hash table (collisions 1001/1012/1023, remove head/middle/tail, `==` identity) and cart (merge, remove head/middle/last, clear) | PASS, checked with a throw-away test class that is **not** part of the 18-class project |
| Main driven with piped input (letters, negative, zero, invalid prices) | Re-prompts instead of crashing; add/browse/cart/checkout/receipt flow printed correctly |
| Source scan | only `java.util.Scanner` is imported; no collection class used; no literals 5/10/11/1001/5001 outside `Constants` (apart from UI menu numbers) |
| Mutation check | Removing the ID tie-break from `compare()` makes both test classes fail, so the tests are able to catch that bug |

**Not verified / limits:**
- The Mermaid diagrams were written by hand and cross-checked against the code, but I could not render them in this environment; if one fails to render, paste it into mermaid.live.
- `Main` was tested with scripted input only, not with a person typing in a real terminal.
- Only Java 21 was used for compiling and running (and `run.sh` was not executed, see above); the code uses no feature newer than Java 8 but I did not test an older JDK.
- Hash table and cart have no test class in the PDF's list, so their checks live only in the throw-away test mentioned above.

---------------------------------------------------------------------

## 9. Requirement checklist

### 9.1 Rules (PDF section 0 and docx "Store rules" / "Build rules")

| Requirement | Where / how |
|---|---|
| Java; no built-in lists/stacks/queues/maps/sets/trees | Arrays and nodes only; `Scanner` is the sole `java.util` import |
| Each module its own class/file | 18 files, one class each |
| Every module has `count()`/`size()` and `display()` | BST `size()`+`display()`; Hash `count()`+`display()`; Cart `count()`+`display(hash)`; Queue `count()`+`display()`; Stack `count()`+`display()` |
| Return arrays, never null; exact length; empty = length 0 | `searchPrice`, `searchRange`, `topK*` (two-pass count then fill) |
| BST and hash hold the same objects | `StoreService.addProduct` creates one `Product`, inserts into both; `StoreTest` checks `==` and sync |
| BST key = (price, ID), smaller left | `ProductBST.compare`, used by insert/delete |
| Prices/quantities positive ints, stock ≥ 0 | `addProduct`, `updatePrice`, `updateStock`, `addToCart` validation |
| IDs from 1001 / 5001, never reused | `IdGenerator`; tested in scenarios 1 and 3 |
| Constants in one class | `Constants` (5, 10, 11, 1001, 5001 + result codes) |
| No printing in structures except `display()` | Logic returns values. Exceptions required by the PDF itself: traversals print (P3), `Order.printReceipt()` |
| Start with an empty store | `StoreService` starts with empty structures |
| One active cart; same product merges; stock checked at add and at checkout | `addToCart`, `checkout` |
| Checkout validates everything first; saves names/qty/current prices; reduces stock; gets order ID; clears cart; failure changes nothing | `StoreService.checkout`; scenarios 7 and 8 |
| Process next: remove from queue, show receipt, no second stock reduction | `processNextOrder`; scenario 10 |
| Pending orders keep original prices | `OrderItem` snapshot; scenario 9 |
| Exact price search returns all matches | `searchPrice`; scenario 2 |
| Closest tie → lower price then lower ID | `findClosest`; BSTTest, scenario 12 |
| Top-K up to K or fewer; out-of-stock included and marked | `topK*`, `Product.toString`; scenario 12 |
| Successful ID lookup pushes; full → clear first; skip deleted when displaying | `searchById`, `RecentStack.push`, `displayRecentlyViewed`; scenario 11 |
| Do not sort an array to replace BST ops | No sort anywhere in `src/` |

### 9.2 Class by class (PDF pages 3–24)

| Class | Required items | Done |
|---|---|---|
| **Constants** | 5 numbers + 8 result codes | ✔ (+ `NO_ID`, see §7 #3) |
| **Product** | fields; ctor; getters; `setPrice` (with warning comment); `setStock`; `reduceStock`; `isOutOfStock`; `toString` in the given format with `** OUT OF STOCK **` | ✔ |
| **CartItem** | ctor, `getProductId`, `getQuantity`, `setQuantity`, `addQuantity` | ✔ |
| **OrderItem** | 4 fields, getters, `getSubtotal` | ✔ |
| **Order** | ctor, `getOrderId`, `getItem`, `getItemCount`, `getTotal`, `containsProduct`, `printReceipt` | ✔ |
| **IdGenerator** | `nextProductId`, `nextOrderId`, `peekNextProductId`, `peekNextOrderId` | ✔ |
| **BSTNode** | product, left, right, ctor | ✔ |
| **ProductBST** (P2) | `compare`, `insert`, `searchPrice`, `findMin`, `findMax`, `size`, `height`, `countLeaves`, `isEmpty`, `getRoot` | ✔ |
| (P3) | `delete`, `deleteNode`, `inorder`, `preorder`, `postorder`, `inorderDescending` | ✔ |
| (P4) | `searchRange`, `findClosest`, `topKCheapest`, `topKExpensive` | ✔ |
| (P5) | `display`, `displayStats` ("N/A" when empty, "Tree is empty.") | ✔ |
| **BSTTest** | empty, skewed/random/equal, 3 delete cases (+root, equal-price), 3+ matches, range edges, closest ties, top-K > size, height/leaves | ✔ |
| **HashNode / ProductHashTable** | 11 buckets, `hash`, `insert` (head), `search`, `remove`, `contains`, `count`, `display` in `Bucket i: [id] -> null` format | ✔ |
| **CartNode / ShoppingCart** | `addItem`, `removeItem`, `contains`, `getQuantity`, `getItemAt`, `isEmpty`, `clear`, `count`, `display(hash)` ("Cart is empty.") | ✔ |
| **OrderQueue** | circular, cap 5, `enqueue`, `dequeue` (nulls slot), `peek`, `isFull`, `isEmpty`, `containsProduct` (wrap-around), `count`, `display` ("No pending orders.") | ✔ |
| **RecentStack** | cap 10, `push` (clear if full), `pop`, `peek`, `getAt`, `isFull`, `isEmpty`, `clear`, `count`, `display` | ✔ |
| **StoreService** | all methods in the PDF's Admin / Browse / Cart / Checkout / Process / Dashboard tables | ✔ |
| **Main** | main loop (Admin/Customer/Exit), `adminMenu`, `customerMenu`, `readInt`, `readPositiveInt`, `readNonNegativeInt`, code→message helper, "No products found.", `nextLine()` only, no business logic | ✔ |
| **StoreTest** | the 12 scenarios | ✔ (plus a few extra checks inside them) |

### 9.3 Final checklist from the PDF

- [x] No `java.util` collection classes (only `Scanner`)
- [x] BST and hash always hold the same objects and count (`inSync()` helper in `StoreTest`)
- [x] Constants only in `Constants`
- [x] Equal prices work in insert, search, delete, range, closest, top-K
- [x] Checkout changes nothing on failure
- [x] Stock reduced once (checkout), never at processing
- [x] Removal refused for items in the cart or pending orders
- [x] Every module has `count()`/`size()` and `display()`
- [x] Each class in its own file
