namespace E.ABP.Modules.AdminManagement.Application.Contracts.Dtos;

public class OptionResponse<T>
{
    
    // public OptionResponse(T value, String label) {
    //     this.value = value;
    //     this.label = label;
    // }
    //
    // public OptionResponse(T value, String label, List<OptionResponse<T>> children) {
    //     this.value = value;
    //     this.label = label;
    //     this.children= children;
    // }

    // @Schema(description="选项的值")
    public T value{ get; set; }

    // @Schema(description="选项的标签")
    public string label{ get; set; }
    // @Schema(description="子选项列表")
    // @JsonInclude(value = JsonInclude.Include.NON_EMPTY)
    public List<OptionResponse<T>> children { get; set; } = new();

}