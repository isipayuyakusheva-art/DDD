namespace GIA_WPF_Template
{
    public class ProductItem
    {
        public int Id { get; set; }
        public string Article { get; set; }
        public string Name { get; set; }
        public int CategoryId { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public int ManufacturerId { get; set; }
        public string Manufacturer { get; set; }
        public int SupplierId { get; set; }
        public string Supplier { get; set; }
        public decimal Price { get; set; }
        public int UnitId { get; set; }
        public string Unit { get; set; }
        public int Quantity { get; set; }
        public int Discount { get; set; }
        public string ImagePath { get; set; }
        public string ImageFullPath { get; set; }
        public decimal FinalPrice { get; set; }
        public string PriceText { get; set; }
        public string FinalPriceText { get; set; }
        public string DiscountText { get; set; }
        public string RowBackground { get; set; }
    }

    public class DictionaryItem
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
