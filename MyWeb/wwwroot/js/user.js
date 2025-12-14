var dataTable;
$(document).ready(function () {
    loadDataTable();
});

function loadDataTable() {
    dataTable = $('#tblData').DataTable({
        //tblData is the id of the table in the view
        "ajax": { url: '/Admin/user/Getall'},
        "columns": [
        { data: 'name' },
        { data: 'email' },
        { data: 'phoneNumber' },
        { data: 'company.name' },
        { data: 'role' },
            {
                data: {id:"id", lockoutEnd:"lockoutEnd"},
                "render": function (data) {
                    var today = new Date().getTime();
                    var lockout = new Date(data.lockoutEnd).getTime();

                    if (lockout > today) {
                        return `
                        <div class="text-center">
                        <a onclick=LockUnlock('${data.id}') class="btn btn-danger text-white" style="cursor:pointer; width:100px;">
                        <i class="bi bi-lock-fill"></i> Lock
                        </a>
                        
                        
                        </div>
                        `
                    }
                    else {
                        return `
                        <div class="text-center">
                        <a onclick=LockUnlock('${data.id}') class="btn btn-success text-white" style="cursor:pointer; width:100px;">
                        <i class="bi bi-unlock-fill"></i> Unlock
                        </a>
                        
                        </div>
                        `
                    }

                    //return `<div class="w-75 btn-group" role="group">
                    //<a href="/admin/company/upsert?id=${data}" class="btn btn-primary mx-2"> <i class="bi bi-pencil-square"></i> Edit</a>
                    //<a onClick=Delete('/admin/company/delete/${data}') class="btn btn-danger mx-2"> <i class="bi bi-trash-fill"></i> Edit</a>
                    //</div>`
                }
            }
        ]
    });
}

function LockUnlock(id) {
    $.ajax({
        type: "POST",
        url: '/Admin/User/LockUnlock',
        data: JSON.stringify(id),
        contentType: "application/json",
        success: function (data) {
            if (data.success) {
                toastr.success(data.message);
                dataTable.ajax.reload();
            }
        }
    });
}